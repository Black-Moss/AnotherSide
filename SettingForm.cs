using AnotherSide.Helpers;
using AnotherSide.Models;
using AnotherSide.Services;

namespace AnotherSide;

// 设置界面 - 使用 TabControl 分页
public partial class SettingForm : Form
{
    private static readonly string[] DirectionKeys =
    [
        "left",
        "right",
        "top",
        "bottom",
        "top_left",
        "top_right",
        "bottom_left",
        "bottom_right"
    ];

    private readonly ScreenArrowRenderer _arrowRenderer;
    private readonly Label[] _lblArrowDirImages = new Label[8];
    private readonly WindowSnapService _snapService;

    // 8方向图片路径
    private readonly TextBox[] _txtArrowDirImages = new TextBox[8];
    private Button _btnCancel, _btnOK, _btnApply;
    private Button _btnStart, _btnStop, _btnRecord, _btnRestore;
    private readonly CheckBox _chkAutoMonitorOnStart;
    private CheckBox _chkAutoStart;
    private readonly CheckBox _chkHideSettingsOnStart;

    // 边缘设置控件
    private CheckBox _chkLeft, _chkRight, _chkTop, _chkBottom;
    private CheckBox _chkRestoreOnExit;
    private CheckBox _chkTopLeft, _chkTopRight, _chkBottomLeft, _chkBottomRight;
    private CheckBox _chkUseHide;

    // 自定义设置控件
    private ComboBox _cmbArrowMode;
    private ContextMenuStrip _contextMenu;


    // 语言
    private ComboBox _languageCombo;
    private Label _lblAnimationDuration, _lblSnapBackCooldown, _lblUseHide;
    private Label _lblAppWhite, _lblAppBlack;

    private Label _lblArrowMode, _lblArrowSize, _lblArrowSinglePath;
    private Label _lblFilterHint;
    private Label _lblLanguage;

    // 标签控件（用于本地化更新）
    private Label _lblSnapDistance, _lblCheckInterval, _lblPopupThreshold;
    private Label _lblSnapTolerancePx, _lblSnapToleranceMs;
    private Label _lblTitleWhite, _lblTitleBlack;
    private NotifyIcon _notifyIcon;

    // 显示参数控件
    private NumericUpDown _numAnimationDuration;
    private NumericUpDown _numArrowSize;
    private NumericUpDown _numCheckInterval;
    private NumericUpDown _numPopupThreshold;
    private NumericUpDown _numSnapBackCooldown;

    // 基本设置控件
    private NumericUpDown _numSnapDistance;
    private NumericUpDown _numSnapToleranceMs;
    private NumericUpDown _numSnapTolerancePx;

    private SnapSettings _settings = new();
    private ToolStripStatusLabel _statusLabel;
    private TabControl _tabControl;
    private TabPage _tabGeneral, _tabEdges, _tabDisplay, _tabFilter, _tabCustom, _tabAbout;
    private TextBox _txtAppWhite, _txtAppBlack;
    private TextBox _txtArrowSinglePath;

    // 过滤设置控件
    private TextBox _txtTitleWhite, _txtTitleBlack;

    public SettingForm(WindowSnapService snapService)
    {
        _snapService = snapService;
        _notifyIcon = new NotifyIcon();
        _contextMenu = new ContextMenuStrip();
        _numSnapDistance = new NumericUpDown();
        _numCheckInterval = new NumericUpDown();
        _numPopupThreshold = new NumericUpDown();
        _numSnapTolerancePx = new NumericUpDown();
        _numSnapToleranceMs = new NumericUpDown();
        _lblSnapTolerancePx = new Label();
        _lblSnapToleranceMs = new Label();
        _chkAutoStart = new CheckBox();
        _chkAutoMonitorOnStart = new CheckBox();
        _chkHideSettingsOnStart = new CheckBox();
        _chkRestoreOnExit = new CheckBox();
        _chkLeft = new CheckBox();
        _chkRight = new CheckBox();
        _chkTop = new CheckBox();
        _chkBottom = new CheckBox();
        _chkTopLeft = new CheckBox();
        _chkTopRight = new CheckBox();
        _chkBottomLeft = new CheckBox();
        _chkBottomRight = new CheckBox();
        _numAnimationDuration = new NumericUpDown();
        _numSnapBackCooldown = new NumericUpDown();
        _chkUseHide = new CheckBox();
        _lblUseHide = new Label();
        _txtTitleWhite = new TextBox();
        _txtTitleBlack = new TextBox();
        _txtAppWhite = new TextBox();
        _txtAppBlack = new TextBox();
        _lblTitleWhite = new Label();
        _lblTitleBlack = new Label();
        _lblAppWhite = new Label();
        _lblAppBlack = new Label();
        _lblFilterHint = new Label();
        _cmbArrowMode = new ComboBox();
        _numArrowSize = new NumericUpDown();
        _txtArrowSinglePath = new TextBox();
        _lblArrowMode = new Label();
        _lblArrowSize = new Label();
        _lblArrowSinglePath = new Label();
        _tabCustom = new TabPage();
        for (var i = 0; i < 8; i++)
        {
            _txtArrowDirImages[i] = new TextBox();
            _lblArrowDirImages[i] = new Label();
        }

        _languageCombo = new ComboBox();
        _lblSnapDistance = new Label();
        _lblCheckInterval = new Label();
        _lblPopupThreshold = new Label();
        _lblAnimationDuration = new Label();
        _lblSnapBackCooldown = new Label();
        _lblLanguage = new Label();
        _btnStart = new Button();
        _btnStop = new Button();
        _btnRecord = new Button();
        _btnRestore = new Button();
        _btnCancel = new Button();
        _btnOK = new Button();
        _btnApply = new Button();
        _statusLabel = new ToolStripStatusLabel();
        _tabControl = new TabControl();
        _tabGeneral = new TabPage();
        _tabEdges = new TabPage();
        _tabDisplay = new TabPage();
        _tabFilter = new TabPage();
        _tabAbout = new TabPage();
        _arrowRenderer = new ScreenArrowRenderer();
        InitializeComponent();
        InitializeCustomComponents();
        LoadSettings();
        UpdateUILanguage();

        LocalizationService.Instance.OnLanguageChanged += OnLanguageChanged;

        // 根据设置自动启动监控（在事件订阅和 UI 初始化之后）
        if (_settings.Base.AutoMonitorOnStart && !_snapService.IsRunning)
        {
            _snapService.Start();
            WatchdogHelper.StartWatchdog();
        }

        // 同步按钮状态与实际运行状态
        _btnStart.Enabled = !_snapService.IsRunning;
        _btnStop.Enabled = _snapService.IsRunning;
    }

    private void InitializeCustomComponents()
    {
        Size = new Size(520, 480);
        MinimumSize = new Size(480, 350);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimizeBox = true;
        MaximizeBox = false;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        var mainPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Padding = new Padding(8)
        };
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // === TabControl ===
        _tabControl = new TabControl { Dock = DockStyle.Fill };

        // --- 常规标签页 ---
        _tabGeneral = new TabPage();
        BuildGeneralTab(_tabGeneral);
        _tabControl.TabPages.Add(_tabGeneral);

        // --- 边缘标签页 ---
        _tabEdges = new TabPage();
        BuildEdgesTab(_tabEdges);
        _tabControl.TabPages.Add(_tabEdges);

        // --- 显示参数标签页 ---
        _tabDisplay = new TabPage();
        BuildDisplayTab(_tabDisplay);
        _tabControl.TabPages.Add(_tabDisplay);

        // --- 过滤标签页 ---
        _tabFilter = new TabPage();
        BuildFilterTab(_tabFilter);
        _tabControl.TabPages.Add(_tabFilter);

        // --- 自定义标签页 ---
        _tabCustom = new TabPage();
        BuildCustomTab(_tabCustom);
        _tabControl.TabPages.Add(_tabCustom);

        // --- 关于标签页 ---
        _tabAbout = new TabPage();
        BuildAboutTab(_tabAbout);
        _tabControl.TabPages.Add(_tabAbout);

        mainPanel.Controls.Add(_tabControl, 0, 0);

        // === 按钮 ===
        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(2)
        };

        _btnCancel = new Button
        {
            Size = new Size(80, 30),
            DialogResult = DialogResult.Cancel
        };
        _btnCancel.Click += (_, _) => Close();

        _btnOK = new Button
        {
            Size = new Size(80, 30),
            DialogResult = DialogResult.OK
        };
        _btnOK.Click += BtnOK_Click;

        _btnApply = new Button
        {
            Size = new Size(80, 30)
        };
        _btnApply.Click += BtnApply_Click;

        _btnStart = new Button
        {
            Size = new Size(100, 30),
            Name = "btnStart"
        };
        _btnStart.Click += (_, _) => StartMonitoring();

        _btnStop = new Button
        {
            Size = new Size(100, 30),
            Enabled = false,
            Name = "btnStop"
        };
        _btnStop.Click += (_, _) => StopMonitoring();

        _btnRecord = new Button
        {
            Size = new Size(100, 30),
            Name = "btnRecord"
        };
        _btnRecord.Click += (_, _) => _snapService.RecordAllWindowLayouts();

        _btnRestore = new Button
        {
            Size = new Size(100, 30),
            Name = "btnRestore"
        };
        _btnRestore.Click += (_, _) => _snapService.RestoreSnappedWindows();

        buttonPanel.Controls.AddRange(_btnCancel, _btnOK, _btnApply, _btnRestore, _btnRecord, _btnStop, _btnStart);
        mainPanel.Controls.Add(buttonPanel, 0, 2);

        // === 状态栏 ===
        var statusStrip = new StatusStrip();
        _statusLabel = new ToolStripStatusLabel();
        statusStrip.Items.Add(_statusLabel);
        Controls.Add(statusStrip);

        Controls.Add(mainPanel);

        // 初始化系统托盘
        InitializeNotifyIcon();

        // 订阅事件
        _snapService.OnStatusChanged += msg =>
        {
            if (InvokeRequired) Invoke(() => _statusLabel.Text = msg);
            else _statusLabel.Text = msg;
        };

        _snapService.OnEdgeStateChanged += (info, edge, snapState) =>
        {
            if (InvokeRequired) Invoke(() => HandleEdgeStateChanged(info, edge, snapState));
            else HandleEdgeStateChanged(info, edge, snapState);
        };
    }

    // ====== 常规标签页 ======
    private void BuildGeneralTab(TabPage tab)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Padding = new Padding(10)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // 吸附距离
        _lblSnapDistance = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 4, 0, 0)
        };
        var snapDistPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true
        };
        _numSnapDistance = new NumericUpDown
        {
            Minimum = 5,
            Maximum = 100,
            Value = 20,
            Width = 80
        };
        snapDistPanel.Controls.Add(_numSnapDistance);
        snapDistPanel.Controls.Add(new Label
        {
            Text = "px",
            AutoSize = true,
            Padding = new Padding(4, 4, 0, 0)
        });

        // 检测间隔
        _lblCheckInterval = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 4, 0, 0)
        };
        var checkPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true
        };
        _numCheckInterval = new NumericUpDown
        {
            Minimum = 10,
            Maximum = 1000,
            Value = 50,
            Width = 80
        };
        checkPanel.Controls.Add(_numCheckInterval);
        checkPanel.Controls.Add(new Label
        {
            Text = "ms",
            AutoSize = true,
            Padding = new Padding(4, 4, 0, 0)
        });

        // 弹出阈值
        _lblPopupThreshold = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 4, 0, 0)
        };
        var popupPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true
        };
        _numPopupThreshold = new NumericUpDown
        {
            Minimum = 5,
            Maximum = 50,
            Value = 15,
            Width = 80
        };
        popupPanel.Controls.Add(_numPopupThreshold);
        popupPanel.Controls.Add(new Label
        {
            Text = "px",
            AutoSize = true,
            Padding = new Padding(4, 4, 0, 0)
        });

        // 缩回宽限范围
        _lblSnapTolerancePx = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 4, 0, 0)
        };
        var snapTolPxPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true
        };
        _numSnapTolerancePx = new NumericUpDown
        {
            Minimum = 0,
            Maximum = 200,
            Value = 50,
            Width = 80
        };
        snapTolPxPanel.Controls.Add(_numSnapTolerancePx);
        snapTolPxPanel.Controls.Add(new Label
        {
            Text = "px",
            AutoSize = true,
            Padding = new Padding(4, 4, 0, 0)
        });

        // 弹出宽限时间
        _lblSnapToleranceMs = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 4, 0, 0)
        };
        var snapTolMsPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true
        };
        _numSnapToleranceMs = new NumericUpDown
        {
            Minimum = 0,
            Maximum = 2000,
            Value = 200,
            Width = 80
        };
        snapTolMsPanel.Controls.Add(_numSnapToleranceMs);
        snapTolMsPanel.Controls.Add(new Label
        {
            Text = "ms",
            AutoSize = true,
            Padding = new Padding(4, 4, 0, 0)
        });

        panel.Controls.Add(_lblSnapDistance, 0, 0);
        panel.Controls.Add(snapDistPanel, 1, 0);
        panel.Controls.Add(_lblCheckInterval, 0, 1);
        panel.Controls.Add(checkPanel, 1, 1);
        panel.Controls.Add(_lblPopupThreshold, 0, 2);
        panel.Controls.Add(popupPanel, 1, 2);
        panel.Controls.Add(_lblSnapTolerancePx, 0, 3);
        panel.Controls.Add(snapTolPxPanel, 1, 3);
        panel.Controls.Add(_lblSnapToleranceMs, 0, 4);
        panel.Controls.Add(snapTolMsPanel, 1, 4);

        // 分隔线
        var sep = new Label
        {
            AutoSize = false,
            Height = 1,
            Dock = DockStyle.Top,
            BorderStyle = BorderStyle.Fixed3D
        };
        panel.Controls.Add(sep, 0, 5);
        panel.SetColumnSpan(sep, 2);

        // 功能开关
        _chkAutoStart = new CheckBox
        {
            AutoSize = true,
            Padding = new Padding(0, 4, 0, 0)
        };
        _chkRestoreOnExit = new CheckBox
        {
            AutoSize = true,
            Padding = new Padding(0, 4, 0, 0)
        };

        panel.Controls.Add(_chkAutoStart, 0, 6);
        panel.SetColumnSpan(_chkAutoStart, 2);
        _chkAutoMonitorOnStart.AutoSize = true;
        _chkAutoMonitorOnStart.Padding = new Padding(0, 4, 0, 0);
        panel.Controls.Add(_chkAutoMonitorOnStart, 0, 7);
        panel.SetColumnSpan(_chkAutoMonitorOnStart, 2);
        _chkHideSettingsOnStart.AutoSize = false;
        _chkHideSettingsOnStart.Width = 450;
        _chkHideSettingsOnStart.Padding = new Padding(0, 4, 0, 0);
        panel.Controls.Add(_chkHideSettingsOnStart, 0, 8);
        panel.SetColumnSpan(_chkHideSettingsOnStart, 2);
        panel.Controls.Add(_chkRestoreOnExit, 0, 9);
        panel.SetColumnSpan(_chkRestoreOnExit, 2);

        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true
        };
        scroll.Controls.Add(panel);
        tab.Controls.Add(scroll);
    }

    // ====== 显示参数标签页 ======
    private void BuildDisplayTab(TabPage tab)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Padding = new Padding(10)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // 动画时长
        _lblAnimationDuration = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 4, 0, 0)
        };
        var animPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true
        };
        _numAnimationDuration = new NumericUpDown
        {
            Minimum = 50,
            Maximum = 2000,
            Value = 200,
            Width = 80
        };
        animPanel.Controls.Add(_numAnimationDuration);
        animPanel.Controls.Add(new Label
        {
            Text = "ms",
            AutoSize = true,
            Padding = new Padding(4, 4, 0, 0)
        });

        // 缩回冷却
        _lblSnapBackCooldown = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 4, 0, 0)
        };
        var cooldownPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true
        };
        _numSnapBackCooldown = new NumericUpDown
        {
            Minimum = 100,
            Maximum = 5000,
            Value = 500,
            Width = 80
        };
        cooldownPanel.Controls.Add(_numSnapBackCooldown);
        cooldownPanel.Controls.Add(new Label
        {
            Text = "ms",
            AutoSize = true,
            Padding = new Padding(4, 4, 0, 0)
        });

        _lblUseHide = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 4, 0, 0)
        };
        _chkUseHide = new CheckBox
        {
            AutoSize = true,
            Checked = true,
            Padding = new Padding(0, 4, 0, 0)
        };

        panel.Controls.Add(_lblAnimationDuration, 0, 0);
        panel.Controls.Add(animPanel, 1, 0);
        panel.Controls.Add(_lblSnapBackCooldown, 0, 1);
        panel.Controls.Add(cooldownPanel, 1, 1);
        panel.Controls.Add(_lblUseHide, 0, 2);
        panel.Controls.Add(_chkUseHide, 1, 2);

        // 分隔线
        var sep = new Label
        {
            AutoSize = false,
            Height = 1,
            Dock = DockStyle.Top,
            BorderStyle = BorderStyle.Fixed3D
        };
        panel.Controls.Add(sep, 0, 3);
        panel.SetColumnSpan(sep, 2);

        // 语言选择（唯一的语言选择位置）
        _lblLanguage = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 4, 0, 0)
        };
        _languageCombo = new ComboBox
        {
            Width = 150,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        LoadLanguages();
        _languageCombo.SelectedIndexChanged += LanguageCombo_SelectedIndexChanged;

        panel.Controls.Add(_lblLanguage, 0, 4);
        panel.Controls.Add(_languageCombo, 1, 4);

        panel.PerformLayout();
        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true
        };
        scroll.Controls.Add(panel);
        tab.Controls.Add(scroll);
    }

    // ====== 过滤标签页 ======
    private void BuildFilterTab(TabPage tab)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Padding = new Padding(10)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // 提示
        _lblFilterHint = new Label
        {
            AutoSize = true,
            Dock = DockStyle.Top,
            Padding = new Padding(0, 0, 0, 8),
            ForeColor = SystemColors.GrayText
        };
        panel.Controls.Add(_lblFilterHint, 0, 0);
        panel.SetColumnSpan(_lblFilterHint, 2);

        // 标题白名单
        _lblTitleWhite = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _txtTitleWhite = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            Height = 50,
            ScrollBars = ScrollBars.Vertical
        };
        panel.Controls.Add(_lblTitleWhite, 0, 1);
        panel.Controls.Add(_txtTitleWhite, 1, 1);

        // 标题黑名单
        _lblTitleBlack = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _txtTitleBlack = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            Height = 50,
            ScrollBars = ScrollBars.Vertical
        };
        panel.Controls.Add(_lblTitleBlack, 0, 2);
        panel.Controls.Add(_txtTitleBlack, 1, 2);

        // 应用白名单
        _lblAppWhite = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _txtAppWhite = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            Height = 50,
            ScrollBars = ScrollBars.Vertical
        };
        panel.Controls.Add(_lblAppWhite, 0, 3);
        panel.Controls.Add(_txtAppWhite, 1, 3);

        // 应用黑名单
        _lblAppBlack = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _txtAppBlack = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            Height = 50,
            ScrollBars = ScrollBars.Vertical
        };
        panel.Controls.Add(_lblAppBlack, 0, 4);
        panel.Controls.Add(_txtAppBlack, 1, 4);

        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true
        };
        scroll.Controls.Add(panel);
        tab.Controls.Add(scroll);
    }

    // ====== 自定义标签页 ======
    private void BuildCustomTab(TabPage tab)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            Padding = new Padding(10)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var row = 0;

        // 箭头图片模式
        _lblArrowMode = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _cmbArrowMode = new ComboBox { Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbArrowMode.Items.Add(new ComboBoxItem("single", "单张旋转"));
        _cmbArrowMode.Items.Add(new ComboBoxItem("per_direction", "8方向独立"));
        _cmbArrowMode.Items.Add(new ComboBoxItem("none", "无图片（不显示箭头）"));
        _cmbArrowMode.DisplayMember = nameof(ComboBoxItem.Text);
        _cmbArrowMode.ValueMember = nameof(ComboBoxItem.Value);
        _cmbArrowMode.SelectedIndexChanged += (_, _) => UpdateArrowDirectionVisibility();
        panel.Controls.Add(_lblArrowMode, 0, row);
        panel.Controls.Add(_cmbArrowMode, 1, row);

        // 模式说明
        row++;
        var lblModeHint = new Label
        {
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Padding = new Padding(0, 2, 0, 8),
            MaximumSize = new Size(500, 0)
        };
        _cmbArrowMode.SelectedIndexChanged += (_, _) =>
        {
            var mode = (_cmbArrowMode.SelectedItem as ComboBoxItem)?.Value ?? "";
            var loc = LocalizationService.Instance;
            lblModeHint.Text = mode switch
            {
                "single" => loc.GetString("arrow_hint_single"),
                "per_direction" => loc.GetString("arrow_hint_per_direction"),
                "none" => loc.GetString("arrow_hint_none"),
                _ => ""
            };
        };
        panel.Controls.Add(lblModeHint, 0, row);
        panel.SetColumnSpan(lblModeHint, 3);

        // 图片大小
        row++;
        _lblArrowSize = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _numArrowSize = new NumericUpDown
        {
            Minimum = 16,
            Maximum = 256,
            Value = 64,
            Width = 80
        };
        var sizePanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true
        };
        sizePanel.Controls.Add(_numArrowSize);
        sizePanel.Controls.Add(new Label
        {
            Text = "px",
            AutoSize = true,
            Padding = new Padding(4, 4, 0, 0)
        });
        panel.Controls.Add(_lblArrowSize, 0, row);
        panel.Controls.Add(sizePanel, 1, row);

        // 单张图片（浏览按钮）
        row++;
        _lblArrowSinglePath = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _txtArrowSinglePath = new TextBox
        {
            Width = 250,
            ReadOnly = true
        };
        var btnSingleBrowse = new Button
        {
            Text = "...",
            Width = 30
        };
        btnSingleBrowse.Click += (_, _) => BrowseAndCopyImage(_txtArrowSinglePath);
        var singlePanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true
        };
        singlePanel.Controls.Add(_txtArrowSinglePath);
        singlePanel.Controls.Add(btnSingleBrowse);
        panel.Controls.Add(_lblArrowSinglePath, 0, row);
        panel.Controls.Add(singlePanel, 1, row);

        // 8方向图片（浏览按钮）
        row++;
        for (var i = 0; i < DirectionKeys.Length; i++)
        {
            row++;
            _lblArrowDirImages[i] = new Label
            {
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft
            };
            _txtArrowDirImages[i] = new TextBox { Width = 250, ReadOnly = true };
            var idx = i; // 闭包捕获
            var dir = DirectionKeys[i];
            var btnBrowse = new Button
            {
                Text = "...",
                Width = 30
            };
            btnBrowse.Click += (_, _) => BrowseAndCopyImage(_txtArrowDirImages[idx]);
            var dirPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true
            };
            dirPanel.Controls.Add(_txtArrowDirImages[i]);
            dirPanel.Controls.Add(btnBrowse);
            panel.Controls.Add(_lblArrowDirImages[i], 0, row);
            panel.Controls.Add(dirPanel, 1, row);
        }

        panel.PerformLayout();
        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true
        };
        scroll.Controls.Add(panel);
        tab.Controls.Add(scroll);
    }

    // 确认是否恢复默认设置
    private bool ConfirmReset()
    {
        if (!_settings.Base.ShowResetWarnings) return true;
        var loc = LocalizationService.Instance;
        return MessageBox.Show(loc.GetString("reset_confirm"), loc.GetString("settings"),
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning) == DialogResult.Yes;
    }

    private void ResetGeneral()
    {
        if (!ConfirmReset()) return;
        var def = new BaseSettings();
        _numSnapDistance.Value = def.SnapDistance;
        _numCheckInterval.Value = def.CheckInterval;
        _numPopupThreshold.Value = def.PopupThreshold;
        _numSnapTolerancePx.Value = def.SnapTolerancePx;
        _numSnapToleranceMs.Value = def.SnapToleranceMs;
        _chkAutoStart.Checked = def.AutoStart;
        _chkAutoMonitorOnStart.Checked = def.AutoMonitorOnStart;
        _chkHideSettingsOnStart.Checked = def.HideSettingsOnStart;
        _chkRestoreOnExit.Checked = def.RestoreOnExit;
        _statusLabel.Text = LocalizationService.Instance.GetString("reset_done");
    }

    private void ResetEdges()
    {
        if (!ConfirmReset()) return;
        _chkLeft.Checked = _chkRight.Checked = _chkTop.Checked = _chkBottom.Checked = true;
        _chkTopLeft.Checked = _chkTopRight.Checked = _chkBottomLeft.Checked = _chkBottomRight.Checked = true;
        _statusLabel.Text = LocalizationService.Instance.GetString("reset_done");
    }

    private void ResetDisplay()
    {
        if (!ConfirmReset()) return;
        var def = new DisplaySettings();
        _numAnimationDuration.Value = def.AnimationDurationMs;
        _numSnapBackCooldown.Value = def.SnapBackCooldownMs;
        _chkUseHide.Checked = def.UseHide;
        _statusLabel.Text = LocalizationService.Instance.GetString("reset_done");
    }

    private void ResetFilter()
    {
        if (!ConfirmReset()) return;
        _txtTitleWhite.Text = _txtTitleBlack.Text = _txtAppWhite.Text = _txtAppBlack.Text = "";
        _statusLabel.Text = LocalizationService.Instance.GetString("reset_done");
    }

    private void ResetCustom()
    {
        if (!ConfirmReset()) return;
        var def = new ArrowSettings();
        _cmbArrowMode.SelectedIndex = 0; // single
        _numArrowSize.Value = def.ImageSize;
        _txtArrowSinglePath.Text = def.SingleImagePath;
        for (var i = 0; i < DirectionKeys.Length; i++)
            _txtArrowDirImages[i].Text = "";
        UpdateArrowDirectionVisibility();
        _statusLabel.Text = LocalizationService.Instance.GetString("reset_done");
    }

    private void ResetAll()
    {
        var loc = LocalizationService.Instance;
        if (_settings.Base.ShowResetWarnings)
            if (MessageBox.Show(loc.GetString("reset_all_confirm"), loc.GetString("settings"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

        _settings = new SnapSettings();
        LoadSettings();
        _statusLabel.Text = loc.GetString("reset_done");
    }

    private void UpdateArrowDirectionVisibility()
    {
        var mode = (_cmbArrowMode.SelectedItem as ComboBoxItem)?.Value ?? "";
        var showDirs = mode == "per_direction";
        var showSingle = mode == "single";

        _lblArrowSinglePath.Visible = showSingle;
        _txtArrowSinglePath.Parent!.Visible = showSingle;

        for (var i = 0; i < DirectionKeys.Length; i++)
        {
            _lblArrowDirImages[i].Visible = showDirs;
            _txtArrowDirImages[i].Parent!.Visible = showDirs;
        }
    }

    // 选择图片文件，存储完整路径到文本框
    private static void BrowseAndCopyImage(TextBox targetTextBox)
    {
        using var dialog = new OpenFileDialog();
        var loc = LocalizationService.Instance;
        dialog.Filter = loc.GetString("image_file_filter");
        dialog.Title = loc.GetString("select_arrow_image");

        if (dialog.ShowDialog() == DialogResult.OK)
            targetTextBox.Text = dialog.FileName;
    }

    // ====== 边缘标签页 ======
    private void BuildEdgesTab(TabPage tab)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            Padding = new Padding(20)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 33));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 34));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 33));

        _chkTopLeft = new CheckBox
        {
            AutoSize = true,
            Anchor = AnchorStyles.None,
            Checked = true
        };
        _chkTop = new CheckBox
        {
            AutoSize = true,
            Anchor = AnchorStyles.None,
            Checked = true
        };
        _chkTopRight = new CheckBox
        {
            AutoSize = true,
            Anchor = AnchorStyles.None,
            Checked = true
        };
        _chkLeft = new CheckBox
        {
            AutoSize = true,
            Anchor = AnchorStyles.None,
            Checked = true
        };
        _chkRight = new CheckBox
        {
            AutoSize = true,
            Anchor = AnchorStyles.None,
            Checked = true
        };
        _chkBottomLeft = new CheckBox
        {
            AutoSize = true,
            Anchor = AnchorStyles.None,
            Checked = true
        };
        _chkBottom = new CheckBox
        {
            AutoSize = true,
            Anchor = AnchorStyles.None,
            Checked = true
        };
        _chkBottomRight = new CheckBox
        {
            AutoSize = true,
            Anchor = AnchorStyles.None,
            Checked = true
        };

        // 3x3 网格布局（中心留空）
        panel.Controls.Add(_chkTopLeft, 0, 0);
        panel.Controls.Add(_chkTop, 1, 0);
        panel.Controls.Add(_chkTopRight, 2, 0);
        panel.Controls.Add(_chkLeft, 0, 1);
        // (1,1) 留空
        panel.Controls.Add(_chkRight, 2, 1);
        panel.Controls.Add(_chkBottomLeft, 0, 2);
        panel.Controls.Add(_chkBottom, 1, 2);
        panel.Controls.Add(_chkBottomRight, 2, 2);

        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true
        };
        scroll.Controls.Add(panel);
        tab.Controls.Add(scroll);
    }

    // ====== 关于标签页 ======
    private static void BuildAboutTab(TabPage tab)
    {
        var loc = LocalizationService.Instance;

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(20),
            WrapContents = false
        };

        var lblTitle = new Label
        {
            Text = loc.GetString("app_title"),
            Font = new Font(SystemFonts.DefaultFont.FontFamily, 14, FontStyle.Bold),
            AutoSize = true
        };

        var lblVersion = new Label
        {
            Text = loc.GetString("version",
                Program.Version),
            AutoSize = true
        };

        var lblAuthor = new Label
        {
            Text = loc.GetString("author", "Black_Moss, Mimo, LongCat"),
            AutoSize = true
        };

        var lblDesc = new Label
        {
            Text = loc.GetString("desc"),
            AutoSize = true,
            MaximumSize = new Size(400, 0)
        };

        panel.Controls.Add(lblTitle);
        panel.Controls.Add(new Label { Height = 10 }); // 间距
        panel.Controls.Add(lblVersion);
        panel.Controls.Add(lblAuthor);
        panel.Controls.Add(new Label { Height = 10 });
        panel.Controls.Add(lblDesc);

        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true
        };
        scroll.Controls.Add(panel);
        tab.Controls.Add(scroll);
    }

    // ====== 语言 ======
    private void LoadLanguages()
    {
        _languageCombo.Items.Clear();
        foreach (var culture in LocalizationService.Instance.GetSupportedCultures())
            _languageCombo.Items.Add(culture.DisplayName);

        var current = LocalizationService.Instance.CurrentCulture;
        for (var i = 0; i < _languageCombo.Items.Count; i++)
        {
            if (_languageCombo.Items[i]?.ToString() != GetDisplayName(current)) continue;
            _languageCombo.SelectedIndex = i;
            break;
        }
    }

    private static string GetDisplayName(string code)
    {
        return code switch
        {
            "zh-CN" => "简体中文",
            "en-US" => "English",
            _ => code
        };
    }

    private void LanguageCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        var cultures = LocalizationService.Instance.GetSupportedCultures();
        if (_languageCombo.SelectedIndex >= 0 && _languageCombo.SelectedIndex < cultures.Count)
            LocalizationService.Instance.SetLanguage(cultures[_languageCombo.SelectedIndex].Code);
    }

    private void OnLanguageChanged()
    {
        if (InvokeRequired) Invoke(UpdateUILanguage);
        else UpdateUILanguage();
    }

    private void UpdateUILanguage()
    {
        var loc = LocalizationService.Instance;

        Text = $"{loc.GetString("app_title")} - {loc.GetString("settings")}";

        // 标签页标题
        _tabGeneral.Text = loc.GetString("basic_settings");
        _tabEdges.Text = loc.GetString("enabled_edges");
        _tabDisplay.Text = loc.GetString("display_params");
        _tabFilter.Text = loc.GetString("filter");
        _tabCustom.Text = loc.GetString("custom");
        _tabAbout.Text = loc.GetString("about");

        // 基本设置标签
        _lblSnapDistance.Text = loc.GetString("snap_distance");
        _lblCheckInterval.Text = loc.GetString("check_interval");
        _lblPopupThreshold.Text = loc.GetString("popup_threshold");
        _lblSnapTolerancePx.Text = loc.GetString("snap_tolerance_px");
        _lblSnapToleranceMs.Text = loc.GetString("snap_tolerance_ms");
        _chkAutoStart.Text = loc.GetString("auto_start");
        _chkAutoMonitorOnStart.Text = loc.GetString("auto_monitor_on_start");
        _chkHideSettingsOnStart.Text = loc.GetString("hide_settings_on_start");
        _chkRestoreOnExit.Text = loc.GetString("restore_on_exit");

        // 边缘标签
        _chkLeft.Text = loc.GetString("edge_left");
        _chkRight.Text = loc.GetString("edge_right");
        _chkTop.Text = loc.GetString("edge_top");
        _chkBottom.Text = loc.GetString("edge_bottom");
        _chkTopLeft.Text = loc.GetString("edge_top_left");
        _chkTopRight.Text = loc.GetString("edge_top_right");
        _chkBottomLeft.Text = loc.GetString("edge_bottom_left");
        _chkBottomRight.Text = loc.GetString("edge_bottom_right");

        // 显示参数
        _lblAnimationDuration.Text = loc.GetString("animation_duration");
        _lblSnapBackCooldown.Text = loc.GetString("snap_back_cooldown");
        _lblUseHide.Text = loc.GetString("use_hide");

        // 自定义
        _lblArrowMode.Text = loc.GetString("arrow_image_mode");
        _lblArrowSize.Text = loc.GetString("arrow_image_size");
        _lblArrowSinglePath.Text = loc.GetString("arrow_single_path");
        // 更新 ComboBox（用 Tag 存值，DisplayMember 显示本地化文本）
        var prevMode = (_cmbArrowMode.SelectedItem as ComboBoxItem)?.Value;
        _cmbArrowMode.Items.Clear();
        _cmbArrowMode.Items.Add(new ComboBoxItem("single", loc.GetString("arrow_mode_single")));
        _cmbArrowMode.Items.Add(new ComboBoxItem("per_direction", loc.GetString("arrow_mode_per_direction")));
        _cmbArrowMode.Items.Add(new ComboBoxItem("none", loc.GetString("arrow_mode_none")));
        _cmbArrowMode.DisplayMember = nameof(ComboBoxItem.Text);
        _cmbArrowMode.ValueMember = nameof(ComboBoxItem.Value);
        // 恢复选中
        for (var i = 0; i < _cmbArrowMode.Items.Count; i++)
            if (((ComboBoxItem)_cmbArrowMode.Items[i]!).Value == prevMode)
            {
                _cmbArrowMode.SelectedIndex = i;
                break;
            }

        var dirLocKeys = new[]
        {
            "dir_left",
            "dir_right",
            "dir_top",
            "dir_bottom",
            "dir_top_left",
            "dir_top_right",
            "dir_bottom_left",
            "dir_bottom_right"
        };
        for (var i = 0; i < DirectionKeys.Length; i++)
            _lblArrowDirImages[i].Text = $"  {loc.GetString(dirLocKeys[i])}";

        // 过滤
        _lblFilterHint.Text = loc.GetString("filter_hint");
        _lblTitleWhite.Text = loc.GetString("title_white_list");
        _lblTitleBlack.Text = loc.GetString("title_black_list");
        _lblAppWhite.Text = loc.GetString("app_white_list");
        _lblAppBlack.Text = loc.GetString("app_black_list");

        // 语言
        _lblLanguage.Text = loc.GetString("language") + ':';

        // 按钮
        _btnStart.Text = loc.GetString("start_monitoring");
        _btnStop.Text = loc.GetString("stop_monitoring");
        _btnRecord.Text = loc.GetString("record_layout");
        _btnRestore.Text = loc.GetString("restore_layout");
        _btnCancel.Text = loc.GetString("cancel");
        _btnOK.Text = loc.GetString("ok");
        _btnApply.Text = loc.GetString("apply");

        // 托盘菜单
        _contextMenu.Items[0].Text = loc.GetString("show_settings");
        _contextMenu.Items[1].Text = loc.GetString("start_monitoring");
        _contextMenu.Items[2].Text = loc.GetString("stop_monitoring");
        _contextMenu.Items[4].Text = loc.GetString("exit");

        _notifyIcon.Text = loc.GetString("app_title");
        _statusLabel.Text = loc.GetString("ready");
    }

    private void InitializeNotifyIcon()
    {
        var loc = LocalizationService.Instance;

        _contextMenu = new ContextMenuStrip();
        _contextMenu.Items.Add(loc.GetString("show_settings"), null, (_, _) => ShowFromTray());
        _contextMenu.Items.Add(loc.GetString("start_monitoring"), null, (_, _) => StartMonitoring());
        _contextMenu.Items.Add(loc.GetString("stop_monitoring"), null, (_, _) => StopMonitoring());
        _contextMenu.Items.Add(new ToolStripSeparator());
        _contextMenu.Items.Add(loc.GetString("exit"), null, (_, _) => ExitApplication());

        _notifyIcon = new NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath),
            Text = loc.GetString("app_title"),
            Visible = true,
            ContextMenuStrip = _contextMenu
        };

        _notifyIcon.DoubleClick += (_, _) => ShowFromTray();
    }

    private void LoadSettings()
    {
        _settings = SettingsService.Load();

        _numSnapDistance.Value = _settings.Base.SnapDistance;
        _numCheckInterval.Value = _settings.Base.CheckInterval;
        _numPopupThreshold.Value = _settings.Base.PopupThreshold;
        _numSnapTolerancePx.Value = _settings.Base.SnapTolerancePx;
        _numSnapToleranceMs.Value = _settings.Base.SnapToleranceMs;
        _numAnimationDuration.Value = _settings.Display.AnimationDurationMs;
        _numSnapBackCooldown.Value = _settings.Display.SnapBackCooldownMs;
        _chkUseHide.Checked = _settings.Display.UseHide;
        // 以注册表实际状态为准（防止手动删除注册表项后 UI 不同步）
        _settings.Base.AutoStart = AutoStartHelper.IsAutoStartEnabled();
        _chkAutoStart.Checked = _settings.Base.AutoStart;
        _chkAutoMonitorOnStart.Checked = _settings.Base.AutoMonitorOnStart;
        _chkHideSettingsOnStart.Checked = _settings.Base.HideSettingsOnStart;
        _chkRestoreOnExit.Checked = _settings.Base.RestoreOnExit;

        // 过滤设置
        _txtTitleWhite.Text = string.Join(Environment.NewLine, _settings.Filter.TitleWhiteList);
        _txtTitleBlack.Text = string.Join(Environment.NewLine, _settings.Filter.TitleBlackList);
        _txtAppWhite.Text = string.Join(Environment.NewLine, _settings.Filter.AppWhiteList);
        _txtAppBlack.Text = string.Join(Environment.NewLine, _settings.Filter.AppBlackList);

        _chkLeft.Checked = _settings.IsEdgeEnabled(EdgeType.Left);
        _chkRight.Checked = _settings.IsEdgeEnabled(EdgeType.Right);
        _chkTop.Checked = _settings.IsEdgeEnabled(EdgeType.Top);
        _chkBottom.Checked = _settings.IsEdgeEnabled(EdgeType.Bottom);
        _chkTopLeft.Checked = _settings.IsEdgeEnabled(EdgeType.TopLeft);
        _chkTopRight.Checked = _settings.IsEdgeEnabled(EdgeType.TopRight);
        _chkBottomLeft.Checked = _settings.IsEdgeEnabled(EdgeType.BottomLeft);
        _chkBottomRight.Checked = _settings.IsEdgeEnabled(EdgeType.BottomRight);

        // 自定义设置
        for (var i = 0; i < _cmbArrowMode.Items.Count; i++)
            if (((ComboBoxItem)_cmbArrowMode.Items[i]!).Value == _settings.Custom.Arrow.ImageMode)
            {
                _cmbArrowMode.SelectedIndex = i;
                break;
            }

        _numArrowSize.Value = _settings.Custom.Arrow.ImageSize;
        _txtArrowSinglePath.Text = _settings.Custom.Arrow.SingleImagePath;
        for (var i = 0; i < DirectionKeys.Length; i++)
            _txtArrowDirImages[i].Text = _settings.Custom.Arrow.DirectionImages.GetValueOrDefault(DirectionKeys[i], "");
        UpdateArrowDirectionVisibility();
    }

    private void SaveSettings()
    {
        _settings.Base.SnapDistance = (int)_numSnapDistance.Value;
        _settings.Base.CheckInterval = (int)_numCheckInterval.Value;
        _settings.Base.PopupThreshold = (int)_numPopupThreshold.Value;
        _settings.Base.SnapTolerancePx = (int)_numSnapTolerancePx.Value;
        _settings.Base.SnapToleranceMs = (int)_numSnapToleranceMs.Value;
        _settings.Display.AnimationDurationMs = (int)_numAnimationDuration.Value;
        _settings.Display.SnapBackCooldownMs = (int)_numSnapBackCooldown.Value;
        _settings.Display.UseHide = _chkUseHide.Checked;
        _settings.Base.AutoStart = _chkAutoStart.Checked;
        // 同步注册表自启动项
        AutoStartHelper.SetAutoStart(_chkAutoStart.Checked);
        _settings.Base.AutoMonitorOnStart = _chkAutoMonitorOnStart.Checked;
        _settings.Base.HideSettingsOnStart = _chkHideSettingsOnStart.Checked;
        _settings.Base.RestoreOnExit = _chkRestoreOnExit.Checked;

        // 过滤设置（每行一个，去除空行）
        _settings.Filter.TitleWhiteList = [.. _txtTitleWhite.Lines.Where(l => !string.IsNullOrWhiteSpace(l))];
        _settings.Filter.TitleBlackList = [.. _txtTitleBlack.Lines.Where(l => !string.IsNullOrWhiteSpace(l))];
        _settings.Filter.AppWhiteList = [.. _txtAppWhite.Lines.Where(l => !string.IsNullOrWhiteSpace(l))];
        _settings.Filter.AppBlackList = [.. _txtAppBlack.Lines.Where(l => !string.IsNullOrWhiteSpace(l))];

        _settings.SetEdgeEnabled(EdgeType.Left, _chkLeft.Checked);
        _settings.SetEdgeEnabled(EdgeType.Right, _chkRight.Checked);
        _settings.SetEdgeEnabled(EdgeType.Top, _chkTop.Checked);
        _settings.SetEdgeEnabled(EdgeType.Bottom, _chkBottom.Checked);
        _settings.SetEdgeEnabled(EdgeType.TopLeft, _chkTopLeft.Checked);
        _settings.SetEdgeEnabled(EdgeType.TopRight, _chkTopRight.Checked);
        _settings.SetEdgeEnabled(EdgeType.BottomLeft, _chkBottomLeft.Checked);
        _settings.SetEdgeEnabled(EdgeType.BottomRight, _chkBottomRight.Checked);

        // 自定义设置
        _settings.Custom.Arrow.ImageMode = (_cmbArrowMode.SelectedItem as ComboBoxItem)?.Value ?? "single";
        _settings.Custom.Arrow.ImageSize = (int)_numArrowSize.Value;
        _settings.Custom.Arrow.SingleImagePath = _txtArrowSinglePath.Text;
        _settings.Custom.Arrow.DirectionImages.Clear();
        for (var i = 0; i < DirectionKeys.Length; i++)
            if (!string.IsNullOrWhiteSpace(_txtArrowDirImages[i].Text))
                _settings.Custom.Arrow.DirectionImages[DirectionKeys[i]] = _txtArrowDirImages[i].Text;

        _snapService.UpdateSettings(_settings);
        SettingsService.Save(_settings);

        // 重新加载箭头设置，使更改立即生效
        ScreenArrowRenderer.LoadSettings(_settings.Custom.Arrow);
    }

    private void BtnOK_Click(object? sender, EventArgs e)
    {
        SaveSettings();
        Close();
    }

    private void BtnApply_Click(object? sender, EventArgs e)
    {
        SaveSettings();
    }

    private void StartMonitoring()
    {
        _snapService.Start();
        WatchdogHelper.StartWatchdog();
        _statusLabel.Text = LocalizationService.Instance.GetString("monitoring_started");
        _btnStart.Enabled = false;
        _btnStop.Enabled = true;
    }

    private void StopMonitoring()
    {
        _snapService.Stop();
        WatchdogHelper.StopWatchdog();
        WatchdogHelper.ClearAllRecords();
        _statusLabel.Text = LocalizationService.Instance.GetString("monitoring_stopped");
        _btnStart.Enabled = true;
        _btnStop.Enabled = false;
    }

    private void HandleEdgeStateChanged(WindowInfo info, EdgeType edge,
        WindowSnapState snapState)
    {
        if (snapState == WindowSnapState.NearEdge && edge != EdgeType.None && _settings.Base.ShowArrow)
            _arrowRenderer.Show(info, edge);
        else
            _arrowRenderer.Hide();
    }

    private void ShowFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        _snapService.RestoreSnappedWindows();
        _snapService.Stop();
        WatchdogHelper.StopWatchdog();
        WatchdogHelper.ClearAllRecords();
        _arrowRenderer.Dispose();
        _notifyIcon.Dispose();
        Application.Exit();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized) Hide();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            WindowState = FormWindowState.Minimized;
            Hide();
        }

        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            LocalizationService.Instance.OnLanguageChanged -= OnLanguageChanged;
            _arrowRenderer.Dispose();
        }

        base.Dispose(disposing);
    }

    private class ComboBoxItem(string value, string text)
    {
        public string Value { get; } = value;
        public string Text { get; } = text;

        public override string ToString()
        {
            return Text;
        }
    }
}