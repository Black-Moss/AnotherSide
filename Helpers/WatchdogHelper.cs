using System.Diagnostics;
using System.Text;
using System.Text.Json;
using AnotherSide.Native;

namespace AnotherSide.Helpers;

/// <summary>
/// 守护进程辅助类 - 确保主程序异常退出时能恢复被吸附的窗口
/// 使用方式：同一个 .exe 通过命令行参数 --watchdog 区分角色
/// </summary>
public static class WatchdogHelper
{
    private static readonly string TempDir = Path.GetTempPath();
    private static readonly string HeartbeatFile = Path.Combine(TempDir, "anotherside_heartbeat.txt");
    private static readonly string SnapStateFile = Path.Combine(TempDir, "anotherside_snap_state.json");
    private static readonly string LogFile = Path.Combine(TempDir, "anotherside_watchdog.log");

    // 心跳超时阈值（秒）：超过此时间未更新心跳视为进程已死
    private const int HeartbeatTimeoutSeconds = 10;
    // 守护进程检查间隔（秒）
    private const int WatchdogCheckIntervalSeconds = 3;
    // 主进程心跳更新间隔（毫秒）
    private const int HeartbeatIntervalMs = 2000;

    private static Process? _watchdogProcess;
    private static System.Windows.Forms.Timer? _heartbeatTimer;
    private static readonly List<SnappedWindowInfo> _snappedWindows = new();
    private static readonly object _lock = new();
    private static int _watchdogRestartCount;
    private const int MaxWatchdogRestarts = 5;

    #region 日志

    private static void Log(string message)
    {
        try
        {
            var line = $"[{DateTime.Now:HH:mm:ss.fff}] {message}{Environment.NewLine}";
            File.AppendAllText(LogFile, line, Encoding.UTF8);
        }
        catch
        {
            // 日志写入失败不影响功能
        }
    }

    #endregion

    #region 主进程端 API

    /// <summary>
    /// 启动守护子进程
    /// </summary>
    public static void StartWatchdog()
    {
        try
        {
            Log("=== 主进程：准备启动守护进程 ===");

            // 确保只有一个守护进程在运行
            StopWatchdog();

            // 写入初始心跳
            WriteHeartbeat();
            Log($"主进程 PID={Environment.ProcessId}, 心跳文件已写入");

            // 启动守护子进程（使用 CREATE_NEW_PROCESS_GROUP 防止被 taskkill 连带杀死）
            var exePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exePath))
            {
                Log("错误：无法获取可执行文件路径");
                return;
            }

            Log($"守护进程启动路径: {exePath}");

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
            if (_watchdogProcess == null)
            {
                Log("错误：Process.Start 返回 null");
                return;
            }

            Log($"守护进程已启动, PID={_watchdogProcess.Id}");

            // 启动心跳定时器（同时负责反向心跳检查）
            _heartbeatTimer = new System.Windows.Forms.Timer { Interval = HeartbeatIntervalMs };
            _heartbeatTimer.Tick += (_, _) =>
            {
                WriteHeartbeat();
                CheckWatchdogAlive();
            };
            _heartbeatTimer.Start();

            Log("心跳定时器已启动");
        }
        catch (Exception ex)
        {
            Log($"启动守护进程失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 停止守护子进程并清理状态文件
    /// </summary>
    public static void StopWatchdog()
    {
        try
        {
            Log("主进程：停止守护进程");

            _heartbeatTimer?.Stop();
            _heartbeatTimer?.Dispose();
            _heartbeatTimer = null;

            if (_watchdogProcess != null && !_watchdogProcess.HasExited)
            {
                _watchdogProcess.Kill(entireProcessTree: false);
                _watchdogProcess.Dispose();
                Log("守护进程已终止");
            }
            _watchdogProcess = null;
        }
        catch (Exception ex)
        {
            Log($"停止守护进程失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 记录窗口被吸附（写入状态文件供守护进程读取）
    /// </summary>
    public static void RecordSnappedWindow(IntPtr hWnd, RECT originalRect, string title, string processName)
    {
        lock (_lock)
        {
            // 移除已存在的记录（避免重复）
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
            Log($"记录吸附窗口: hWnd={hWnd}, 位置=({originalRect.Left},{originalRect.Top}), 标题={title}");
        }
    }

    /// <summary>
    /// 记录窗口已恢复（从状态文件中移除）
    /// </summary>
    public static void RecordWindowRestored(IntPtr hWnd)
    {
        lock (_lock)
        {
            _snappedWindows.RemoveAll(w => w.Handle == hWnd.ToInt64());
            WriteSnapState();
            Log($"记录恢复窗口: hWnd={hWnd}");
        }
    }

    /// <summary>
    /// 清空所有记录
    /// </summary>
    public static void ClearAllRecords()
    {
        lock (_lock)
        {
            _snappedWindows.Clear();
            WriteSnapState();
            Log("清空所有吸附记录");
        }
    }

    /// <summary>
    /// 清理所有状态文件
    /// </summary>
    public static void CleanupFiles()
    {
        Log("清理状态文件");
        TryDeleteFile(HeartbeatFile);
        TryDeleteFile(SnapStateFile);
    }

    #endregion

    #region 守护进程端 API

    /// <summary>
    /// 守护进程入口（在 --watchdog 模式下调用）
    /// </summary>
    public static void RunWatchdog()
    {
        Log("=== 守护进程已启动 ===");

        while (true)
        {
            Thread.Sleep(WatchdogCheckIntervalSeconds * 1000);

            try
            {
                // 检查心跳文件是否存在
                if (!File.Exists(HeartbeatFile))
                {
                    Log("心跳文件不存在，检查是否有需要恢复的窗口");
                    // 只有在有吸附状态时才恢复
                    if (File.Exists(SnapStateFile))
                    {
                        RestoreAndExit();
                    }
                    else
                    {
                        Log("无吸附状态，守护进程退出");
                    }
                    return;
                }

                // 检查心跳是否过期
                var lastWriteTime = File.GetLastWriteTimeUtc(HeartbeatFile);
                var elapsed = DateTime.UtcNow - lastWriteTime;
                if (elapsed.TotalSeconds > HeartbeatTimeoutSeconds)
                {
                    Log($"心跳过期 ({elapsed.TotalSeconds:F1}s > {HeartbeatTimeoutSeconds}s)，主进程可能已死亡");
                    RestoreAndExit();
                    return;
                }

                // 检查心跳文件中的 PID 是否还活着
                var pidText = File.ReadAllText(HeartbeatFile, Encoding.UTF8).Trim();
                if (int.TryParse(pidText, out var pid))
                {
                    var isAlive = IsProcessAlive(pid);
                    if (!isAlive)
                    {
                        Log($"主进程 PID={pid} 已死亡，准备恢复窗口");
                        RestoreAndExit();
                        return;
                    }
                    Log($"守护进程：主进程 PID={pid} 存活，心跳正常");
                }
                else
                {
                    Log($"PID 无法解析: '{pidText}'，视为异常");
                    RestoreAndExit();
                    return;
                }
            }
            catch (Exception ex)
            {
                Log($"检查过程中出错: {ex.Message}");
            }
        }
    }

    private static void RestoreAndExit()
    {
        try
        {
            Log("=== 开始恢复窗口 ===");
            // 读取吸附状态
            if (!File.Exists(SnapStateFile))
            {
                Log("吸附状态文件不存在，无需恢复");
                return;
            }

            var json = File.ReadAllText(SnapStateFile, Encoding.UTF8);
            Log($"吸附状态 JSON: {json}");

            var state = JsonSerializer.Deserialize<SnappedWindowData>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (state?.SnappedWindows == null || state.SnappedWindows.Count == 0)
            {
                Log("吸附状态为空，无需恢复");
                return;
            }

            Log($"需要恢复 {state.SnappedWindows.Count} 个窗口");

            foreach (var window in state.SnappedWindows)
            {
                try
                {
                    var hWnd = new IntPtr(window.Handle);
                    Log($"恢复窗口: hWnd={hWnd}, 标题={window.Title}, 进程={window.ProcessName}");

                    // 检查窗口是否还存在（通过检查窗口矩形是否有效）
                    if (!User32.GetWindowRect(hWnd, out _))
                    {
                        Log($"窗口 hWnd={hWnd} 不存在，跳过");
                        continue;
                    }

                    // 先显示窗口（处理 SW_HIDE 的情况）
                    User32.ShowWindow(hWnd, User32.SW_SHOW);

                    // 恢复窗口到原始位置
                    User32.SetWindowPos(hWnd, User32.HWND_TOP,
                        window.OriginalX, window.OriginalY,
                        window.Width, window.Height,
                        User32.SWP_NOZORDER | User32.SWP_NOACTIVATE);

                    Log($"窗口 hWnd={hWnd} 已恢复到 ({window.OriginalX},{window.OriginalY})");
                }
                catch (Exception ex)
                {
                    Log($"恢复单个窗口失败: {ex.Message}");
                }
            }

            Log("=== 窗口恢复完成 ===");
        }
        catch (Exception ex)
        {
            Log($"恢复过程中出错: {ex.Message}");
        }
        finally
        {
            // 清理文件
            TryDeleteFile(SnapStateFile);
            TryDeleteFile(HeartbeatFile);
            Log("守护进程：文件已清理，退出");
        }
    }

    #endregion

    #region 内部辅助方法

    /// <summary>
    /// 检查守护进程是否存活，如果死亡则重启
    /// </summary>
    private static void CheckWatchdogAlive()
    {
        try
        {
            // 如果没有记录的守护进程，无需检查
            if (_watchdogProcess == null) return;

            // 守护进程还活着，重置重启计数
            if (!_watchdogProcess.HasExited)
            {
                _watchdogRestartCount = 0;
                return;
            }

            // 守护进程已死亡
            Log($"守护进程已死亡 (PID={_watchdogProcess.Id})，准备重启");

            if (_watchdogRestartCount >= MaxWatchdogRestarts)
            {
                Log($"守护进程重启次数已达上限 ({MaxWatchdogRestarts})，不再重启");
                return;
            }

            _watchdogRestartCount++;
            Log($"第 {_watchdogRestartCount} 次重启守护进程");

            // 重新启动守护进程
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
            Log($"守护进程已重启, 新 PID={_watchdogProcess?.Id}");
        }
        catch (Exception ex)
        {
            Log($"检查守护进程状态失败: {ex.Message}");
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
            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(state, options);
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
            // 进程不存在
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

    #endregion
}

#region 数据模型

/// <summary>
/// 被吸附窗口的信息（用于 JSON 序列化）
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
/// 吸附状态数据（用于 JSON 序列化）
/// </summary>
public class SnappedWindowData
{
    public List<SnappedWindowInfo> SnappedWindows { get; set; } = new();
}

#endregion
