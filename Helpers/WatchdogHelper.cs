using System.Diagnostics;
using System.Text;
using System.Text.Json;
using AnotherSide.Native;
using Timer = System.Windows.Forms.Timer;

namespace AnotherSide.Helpers;

/// <summary>
///     守护进程辅助类 - 确保主程序异常退出时能恢复被吸附的窗口
///     使用方式：同一个 .exe 通过命令行参数 --watchdog 区分角色
/// </summary>
public static class WatchdogHelper
{
    // 心跳超时阈值（秒）：超过此时间未更新心跳视为进程已死
    private const int HeartbeatTimeoutSeconds = 10;

    // 守护进程检查间隔（秒）
    private const int WatchdogCheckIntervalSeconds = 3;

    // 主进程心跳更新间隔（毫秒）
    private const int HeartbeatIntervalMs = 2000;

    // 守护进程最大重启次数（防止无限循环）
    private const int MaxWatchdogRestarts = 5;
    private static readonly string TempDir = Path.GetTempPath();
    private static readonly string HeartbeatFile = Path.Combine(TempDir, "anotherside_heartbeat.txt");
    private static readonly string SnapStateFile = Path.Combine(TempDir, "anotherside_snap_state.json");

    private static Process? _watchdogProcess;
    private static Timer? _heartbeatTimer;
    private static readonly List<SnappedWindowInfo> _snappedWindows = [];
    private static readonly Lock _lock = new();
    private static int _watchdogRestartCount;

    private static readonly JsonSerializerOptions _serializeOptions = new() { WriteIndented = true };
    private static readonly JsonSerializerOptions _deserializeOptions = new() { PropertyNameCaseInsensitive = true };

    /// <summary>
    ///     启动守护子进程
    /// </summary>
    public static void StartWatchdog()
    {
        try
        {
            // 确保只有一个守护进程在运行
            StopWatchdog();

            // 写入初始心跳
            WriteHeartbeat();

            // 启动守护子进程
            var exePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exePath)) return;

            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = "--watchdog",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            _watchdogProcess = Process.Start(psi);
            if (_watchdogProcess == null) return;

            // 启动心跳定时器（同时负责反向心跳检查）
            _heartbeatTimer = new Timer { Interval = HeartbeatIntervalMs };
            _heartbeatTimer.Tick += (_, _) =>
            {
                WriteHeartbeat();
                CheckWatchdogAlive();
            };
            _heartbeatTimer.Start();
        }
        catch
        {
            // 守护进程启动失败不应影响主程序运行
        }
    }

    /// <summary>
    ///     停止守护子进程并清理状态文件
    /// </summary>
    public static void StopWatchdog()
    {
        try
        {
            _heartbeatTimer?.Stop();
            _heartbeatTimer?.Dispose();
            _heartbeatTimer = null;

            if (_watchdogProcess is { HasExited: false })
            {
                _watchdogProcess.Kill(false);
                _watchdogProcess.Dispose();
            }

            _watchdogProcess = null;
        }
        catch
        {
            // ignored
        }
    }

    /// <summary>
    ///     记录窗口被吸附（写入状态文件供守护进程读取）
    /// </summary>
    public static void RecordSnappedWindow(IntPtr hWnd, RECT originalRect, string title, string processName)
    {
        lock (_lock)
        {
            _snappedWindows.RemoveAll(w => w.Handle == hWnd.ToInt64());
            _snappedWindows.Add(new SnappedWindowInfo
            {
                Handle = hWnd.ToInt64(),
                OriginalX = originalRect.Left,
                OriginalY = originalRect.Top,
                Width = originalRect.Width,
                Height = originalRect.Height,
                Title = title,
                ProcessName = processName
            });
            WriteSnapState();
        }
    }

    /// <summary>
    ///     清空所有记录
    /// </summary>
    public static void ClearAllRecords()
    {
        lock (_lock)
        {
            _snappedWindows.Clear();
            WriteSnapState();
        }
    }

    /// <summary>
    ///     清理所有状态文件
    /// </summary>
    public static void CleanupFiles()
    {
        TryDeleteFile(HeartbeatFile);
        TryDeleteFile(SnapStateFile);
    }

    /// <summary>
    ///     守护进程入口（在 --watchdog 模式下调用）
    /// </summary>
    public static void RunWatchdog()
    {
        while (true)
        {
            Thread.Sleep(WatchdogCheckIntervalSeconds * 1000);

            try
            {
                // 检查心跳文件是否存在
                if (!File.Exists(HeartbeatFile))
                {
                    // 有吸附状态时才恢复
                    if (File.Exists(SnapStateFile))
                        RestoreAndExit();
                    return;
                }

                // 检查心跳是否过期
                var lastWriteTime = File.GetLastWriteTimeUtc(HeartbeatFile);
                var elapsed = DateTime.UtcNow - lastWriteTime;
                if (elapsed.TotalSeconds > HeartbeatTimeoutSeconds)
                {
                    RestoreAndExit();
                    return;
                }

                // 检查心跳文件中的 PID 是否还活着
                var pidText = File.ReadAllText(HeartbeatFile, Encoding.UTF8).Trim();
                if (int.TryParse(pidText, out var pid))
                {
                    if (IsProcessAlive(pid)) continue;
                }

                RestoreAndExit();
                return;
            }
            catch
            {
                // 检查过程中出错，继续等待
            }
        }
    }

    private static void RestoreAndExit()
    {
        try
        {
            if (!File.Exists(SnapStateFile)) return;

            var json = File.ReadAllText(SnapStateFile, Encoding.UTF8);
            var state = JsonSerializer.Deserialize<SnappedWindowData>(json, _deserializeOptions);

            if (state?.SnappedWindows == null || state.SnappedWindows.Count == 0) return;

            foreach (var window in state.SnappedWindows)
                try
                {
                    var hWnd = new IntPtr(window.Handle);

                    if (!User32.GetWindowRect(hWnd, out _))
                        continue;

                    User32.ShowWindow(hWnd, User32.SW_SHOW);
                    User32.SetWindowPos(hWnd, User32.HWND_TOP,
                        window.OriginalX, window.OriginalY,
                        window.Width, window.Height,
                        User32.SWP_NOZORDER | User32.SWP_NOACTIVATE);
                }
                catch
                {
                    // 单个窗口恢复失败不影响其他窗口
                }
        }
        catch
        {
            // 恢复过程中出错
        }
        finally
        {
            TryDeleteFile(SnapStateFile);
            TryDeleteFile(HeartbeatFile);
        }
    }

    /// <summary>
    ///     检查守护进程是否存活，如果死亡则重启
    /// </summary>
    private static void CheckWatchdogAlive()
    {
        try
        {
            if (_watchdogProcess == null) return;

            // 守护进程还活着，重置重启计数
            if (!_watchdogProcess.HasExited)
            {
                _watchdogRestartCount = 0;
                return;
            }

            // 守护进程已死亡，尝试重启
            if (_watchdogRestartCount >= MaxWatchdogRestarts) return;

            _watchdogRestartCount++;

            _watchdogProcess.Dispose();
            _watchdogProcess = null;

            var exePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exePath)) return;

            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = "--watchdog",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            _watchdogProcess = Process.Start(psi);
        }
        catch
        {
            // 检查守护进程状态失败不影响主程序
        }
    }

    private static void WriteHeartbeat()
    {
        try
        {
            File.WriteAllText(HeartbeatFile, Environment.ProcessId.ToString(), Encoding.UTF8);
        }
        catch
        {
            // 写入失败不影响主程序
        }
    }

    private static void WriteSnapState()
    {
        try
        {
            var state = new SnappedWindowData { SnappedWindows = new List<SnappedWindowInfo>(_snappedWindows) };
            var json = JsonSerializer.Serialize(state, _serializeOptions);
            File.WriteAllText(SnapStateFile, json, Encoding.UTF8);
        }
        catch
        {
            // 写入失败不影响主程序
        }
    }

    private static bool IsProcessAlive(int pid)
    {
        try
        {
            var process = Process.GetProcessById(pid);
            return !process.HasExited;
        }
        catch
        {
            return false;
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // ignored
        }
    }
}

/// <summary>
///     被吸附窗口的信息（用于 JSON 序列化）
/// </summary>
public class SnappedWindowInfo
{
    public long Handle { get; set; }
    public int OriginalX { get; set; }
    public int OriginalY { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public string Title { get; set; } = "";
    public string ProcessName { get; set; } = "";
}

/// <summary>
///     吸附状态数据（用于 JSON 序列化）
/// </summary>
public class SnappedWindowData
{
    public List<SnappedWindowInfo> SnappedWindows { get; set; } = [];
}