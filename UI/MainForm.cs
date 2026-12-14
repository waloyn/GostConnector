using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GostConnector.Models;
using GostConnector.Services;

namespace GostConnector.UI
{
    public class MainForm : Form
    {
        private readonly ProfileManager _profileManager;
        private readonly GostProcessManager _processManager;
        private bool _isUpdatingUi = false;

        // UI 控件
        private ComboBox cboProfiles;
        private Button btnNewProfile;
        private Button btnSaveProfile;
        private Button btnDeleteProfile;

        private TextBox txtCommandLine;
        private Button btnParseCli;
        private Button btnCopyCli;

        private ComboBox cboListenProto;
        private TextBox txtListenAddr;
        private TextBox txtTargetAddr;

        private ComboBox cboForwardProto;
        private TextBox txtForwardServer;
        private TextBox txtAuthParam;
        private TextBox txtExtraArgs;

        private CheckBox chkUseRawCli;
        private CheckBox chkMinimizeToTray;
        private Label lblStatusDot;
        private Label lblStatusText;
        private Button btnToggleConnect;

        private RichTextBox rtbLog;
        private Button btnClearLog;
        private CheckBox chkAutoScroll;

        private NotifyIcon notifyIcon;
        private ContextMenuStrip trayMenu;
        private ToolStripMenuItem trayItemToggle;

        public MainForm()
        {
            _profileManager = new ProfileManager();
            _processManager = new GostProcessManager();

            InitializeComponent();
            SetupEvents();

            LoadProfilesToUi();
            UpdateConnectButtonState(false);
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();

            this.Text = "GOST 转发连接器 (CLI 快捷管理)";
            this.Size = new Size(880, 720);
            this.MinimumSize = new Size(820, 620);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.AutoScaleMode = AutoScaleMode.Font;
            this.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            this.BackColor = Color.FromArgb(246, 248, 250);

            // 主纵向布局面板（使用 TableLayoutPanel 保证高 DPI 和窗口缩放下均自动铺满无多余留白）
            TableLayoutPanel mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                Margin = new Padding(0),
                Padding = new Padding(0),
                BackColor = Color.FromArgb(246, 248, 250)
            };
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // 1. 顶部配置管理栏
            mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // 2. CLI 命令行输入区
            mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // 3. 参数配置与拆解区
            mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // 4. 操作与状态栏
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));// 5. 日志监控区

            // 1. 顶部配置管理栏
            Panel topPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(15, 10, 15, 8),
                Margin = new Padding(0),
                BackColor = Color.White
            };

            TableLayoutPanel topGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 5,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            topGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            Label lblProfile = new Label
            {
                Text = "配置方案:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, 8, 0),
                Font = new Font(this.Font, FontStyle.Bold)
            };
            cboProfiles = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                DisplayMember = "Name",
                Dock = DockStyle.Fill,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = new Padding(0, 3, 10, 3),
                Font = this.Font
            };
            btnNewProfile = new Button
            {
                Text = "➕ 新建",
                Width = 80,
                Height = 28,
                Margin = new Padding(0, 0, 6, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(235, 240, 245),
                Cursor = Cursors.Hand
            };
            btnNewProfile.FlatAppearance.BorderColor = Color.FromArgb(200, 210, 220);

            btnSaveProfile = new Button
            {
                Text = "💾 保存",
                Width = 80,
                Height = 28,
                Margin = new Padding(0, 0, 6, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(235, 240, 245),
                Cursor = Cursors.Hand
            };
            btnSaveProfile.FlatAppearance.BorderColor = Color.FromArgb(200, 210, 220);

            btnDeleteProfile = new Button
            {
                Text = "🗑️ 删除",
                Width = 80,
                Height = 28,
                Margin = new Padding(0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(255, 235, 235),
                ForeColor = Color.DarkRed,
                Cursor = Cursors.Hand
            };
            btnDeleteProfile.FlatAppearance.BorderColor = Color.FromArgb(230, 190, 190);

            topGrid.Controls.Add(lblProfile, 0, 0);
            topGrid.Controls.Add(cboProfiles, 1, 0);
            topGrid.Controls.Add(btnNewProfile, 2, 0);
            topGrid.Controls.Add(btnSaveProfile, 3, 0);
            topGrid.Controls.Add(btnDeleteProfile, 4, 0);
            topPanel.Controls.Add(topGrid);

            // 2. CLI 命令行输入区
            Panel cliPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(15, 2, 15, 6),
                Margin = new Padding(0),
                BackColor = Color.White
            };

            GroupBox gbCli = new GroupBox
            {
                Text = "CLI 命令行 (可直接粘贴完整命令，如 gost -L ... -F ...)",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(10, 6, 10, 10),
                Margin = new Padding(0)
            };

            TableLayoutPanel cliGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 2,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            cliGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            cliGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            cliGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            cliGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            txtCommandLine = new TextBox
            {
                Multiline = true,
                Dock = DockStyle.Fill,
                MinimumSize = new Size(200, 60),
                Height = 60,
                ScrollBars = ScrollBars.Vertical,
                Margin = new Padding(0, 0, 10, 0),
                Font = new Font("Consolas", 9.5F)
            };
            btnParseCli = new Button
            {
                Text = "⚡ 智能解析到表单",
                Width = 140,
                Height = 28,
                Margin = new Padding(0, 0, 0, 4),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(230, 243, 255),
                ForeColor = Color.FromArgb(0, 102, 204),
                Cursor = Cursors.Hand
            };
            btnParseCli.FlatAppearance.BorderColor = Color.FromArgb(165, 205, 245);

            btnCopyCli = new Button
            {
                Text = "📋 复制命令行",
                Width = 140,
                Height = 28,
                Margin = new Padding(0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(240, 240, 240),
                Cursor = Cursors.Hand
            };
            btnCopyCli.FlatAppearance.BorderColor = Color.FromArgb(205, 205, 205);

            cliGrid.Controls.Add(txtCommandLine, 0, 0);
            cliGrid.SetRowSpan(txtCommandLine, 2);
            cliGrid.Controls.Add(btnParseCli, 1, 0);
            cliGrid.Controls.Add(btnCopyCli, 1, 1);
            gbCli.Controls.Add(cliGrid);
            cliPanel.Controls.Add(gbCli);

            // 3. 参数表单区
            Panel paramPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(15, 2, 15, 8),
                Margin = new Padding(0),
                BackColor = Color.White
            };

            GroupBox gbParam = new GroupBox
            {
                Text = "参数配置与拆解",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(10, 6, 10, 10),
                Margin = new Padding(0)
            };

            TableLayoutPanel paramGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 6,
                RowCount = 5,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            // 3 组 [Label + Input] 横向自适应铺满
            paramGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Col 0: 协议 / 中继协议 / 附加参数
            paramGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22F));  // Col 1: 协议下拉框
            paramGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Col 2: 本地端口 / 服务器地址
            paramGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36F));  // Col 3: 本地端口 / 服务器地址输入
            paramGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Col 4: 内网目标 / 鉴权参数
            paramGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));  // Col 5: 内网目标 / 鉴权参数输入

            for (int r = 0; r < 5; r++)
            {
                paramGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }

            // 第 0 行：监听标题 -L
            Label lblListen = new Label
            {
                Text = "【-L 本地监听与目标】",
                Font = new Font(this.Font, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 2, 0, 4),
                ForeColor = Color.FromArgb(30, 70, 120)
            };
            paramGrid.Controls.Add(lblListen, 0, 0);
            paramGrid.SetColumnSpan(lblListen, 6);

            // 第 1 行：监听参数
            Label lblLProto = new Label { Text = "协议:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 6, 0) };
            cboListenProto = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, Dock = DockStyle.Fill, Margin = new Padding(0, 2, 12, 2) };
            cboListenProto.Items.AddRange(new object[] { "tcp", "udp", "http", "socks5", "relay+tcp", "relay+tls" });

            Label lblLAddr = new Label { Text = "本地端口/地址:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 6, 0) };
            txtListenAddr = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 2, 12, 2) };

            Label lblTarget = new Label { Text = "内网目标(Host:Port):", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 6, 0) };
            txtTargetAddr = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 2) };

            paramGrid.Controls.Add(lblLProto, 0, 1);
            paramGrid.Controls.Add(cboListenProto, 1, 1);
            paramGrid.Controls.Add(lblLAddr, 2, 1);
            paramGrid.Controls.Add(txtListenAddr, 3, 1);
            paramGrid.Controls.Add(lblTarget, 4, 1);
            paramGrid.Controls.Add(txtTargetAddr, 5, 1);

            // 第 2 行：转发标题 -F
            Label lblForward = new Label
            {
                Text = "【-F 中继转发节点】",
                Font = new Font(this.Font, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 10, 0, 4),
                ForeColor = Color.FromArgb(30, 70, 120)
            };
            paramGrid.Controls.Add(lblForward, 0, 2);
            paramGrid.SetColumnSpan(lblForward, 6);

            // 第 3 行：转发参数
            Label lblFProto = new Label { Text = "中继协议:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 6, 0) };
            cboForwardProto = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, Dock = DockStyle.Fill, Margin = new Padding(0, 2, 12, 2) };
            cboForwardProto.Items.AddRange(new object[] { "relay+grpc", "relay+tls", "relay+ws", "tcp", "tls", "http", "socks5" });

            Label lblFServer = new Label { Text = "服务器地址:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 6, 0) };
            txtForwardServer = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 2, 12, 2) };

            Label lblAuth = new Label { Text = "鉴权参数 (auth):", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 6, 0) };
            txtAuthParam = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 2) };

            paramGrid.Controls.Add(lblFProto, 0, 3);
            paramGrid.Controls.Add(cboForwardProto, 1, 3);
            paramGrid.Controls.Add(lblFServer, 2, 3);
            paramGrid.Controls.Add(txtForwardServer, 3, 3);
            paramGrid.Controls.Add(lblAuth, 4, 3);
            paramGrid.Controls.Add(txtAuthParam, 5, 3);

            // 第 4 行：附加参数
            Label lblExtra = new Label { Text = "附加参数:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 8, 6, 0) };
            txtExtraArgs = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 8, 0, 2) };

            paramGrid.Controls.Add(lblExtra, 0, 4);
            paramGrid.Controls.Add(txtExtraArgs, 1, 4);
            paramGrid.SetColumnSpan(txtExtraArgs, 5);

            gbParam.Controls.Add(paramGrid);
            paramPanel.Controls.Add(gbParam);

            // 4. 操作与状态栏
            Panel actionPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(15, 8, 15, 8),
                Margin = new Padding(0),
                BackColor = Color.FromArgb(240, 244, 248)
            };

            TableLayoutPanel actionGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 6,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            actionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            actionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            actionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            actionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            actionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F)); // 弹性间隔
            actionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            actionGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            lblStatusDot = new Label
            {
                Text = "●",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = Color.Gray,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, 2, 0)
            };
            lblStatusText = new Label
            {
                Text = "未连接",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, 18, 0),
                Font = new Font(this.Font, FontStyle.Bold)
            };

            chkUseRawCli = new CheckBox
            {
                Text = "直接使用命令行文本启动",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, 16, 0)
            };
            chkMinimizeToTray = new CheckBox
            {
                Text = "关闭时最小化到托盘",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0),
                Checked = true
            };

            btnToggleConnect = new Button
            {
                Text = "🚀 启动连接",
                Width = 150,
                Height = 38,
                Margin = new Padding(0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(16, 124, 65),
                ForeColor = Color.White,
                Font = new Font(this.Font.FontFamily, 10.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnToggleConnect.FlatAppearance.BorderSize = 0;

            actionGrid.Controls.Add(lblStatusDot, 0, 0);
            actionGrid.Controls.Add(lblStatusText, 1, 0);
            actionGrid.Controls.Add(chkUseRawCli, 2, 0);
            actionGrid.Controls.Add(chkMinimizeToTray, 3, 0);
            actionGrid.Controls.Add(btnToggleConnect, 5, 0);
            actionPanel.Controls.Add(actionGrid);

            // 5. 日志监控区
            Panel logPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(15, 6, 15, 15),
                Margin = new Padding(0),
                BackColor = Color.White
            };

            GroupBox gbLog = new GroupBox
            {
                Text = "实时输出日志",
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 6, 10, 10)
            };
            rtbLog = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(28, 28, 28),
                ForeColor = Color.FromArgb(220, 220, 220),
                Font = new Font("Consolas", 9.5F),
                ReadOnly = true,
                BorderStyle = BorderStyle.None
            };

            Panel logSubHeader = new Panel { Dock = DockStyle.Top, Height = 30, Padding = new Padding(0, 0, 0, 4) };
            btnClearLog = new Button
            {
                Text = "清空日志",
                Dock = DockStyle.Right,
                Width = 80,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(245, 245, 245),
                Cursor = Cursors.Hand
            };
            btnClearLog.FlatAppearance.BorderColor = Color.FromArgb(205, 205, 205);

            chkAutoScroll = new CheckBox
            {
                Text = "自动滚动",
                Dock = DockStyle.Right,
                Width = 90,
                Checked = true
            };

            logSubHeader.Controls.Add(chkAutoScroll);
            logSubHeader.Controls.Add(btnClearLog);
            gbLog.Controls.Add(rtbLog);
            gbLog.Controls.Add(logSubHeader);
            logPanel.Controls.Add(gbLog);

            // 组装窗口
            mainLayout.Controls.Add(topPanel, 0, 0);
            mainLayout.Controls.Add(cliPanel, 0, 1);
            mainLayout.Controls.Add(paramPanel, 0, 2);
            mainLayout.Controls.Add(actionPanel, 0, 3);
            mainLayout.Controls.Add(logPanel, 0, 4);
            this.Controls.Add(mainLayout);

            // 6. 系统托盘
            trayMenu = new ContextMenuStrip();
            trayItemToggle = new ToolStripMenuItem("启动连接", null, (s, e) => ToggleConnection());
            var trayItemShow = new ToolStripMenuItem("显示主窗口", null, (s, e) => RestoreFromTray());
            var trayItemExit = new ToolStripMenuItem("退出", null, (s, e) => ExitApplication());
            trayMenu.Items.AddRange(new ToolStripItem[] { trayItemToggle, new ToolStripSeparator(), trayItemShow, trayItemExit });

            notifyIcon = new NotifyIcon
            {
                Text = "GOST 转发连接器",
                Icon = SystemIcons.Application,
                ContextMenuStrip = trayMenu,
                Visible = true
            };
            notifyIcon.DoubleClick += (s, e) => RestoreFromTray();

            this.ResumeLayout(true);
        }

        private void SetupEvents()
        {
            // 配置切换
            cboProfiles.SelectedIndexChanged += (s, e) =>
            {
                if (_isUpdatingUi) return;
                var selected = cboProfiles.SelectedItem as GostProfile;
                if (selected != null)
                {
                    _profileManager.Data.ActiveProfileId = selected.Id;
                    BindProfileToForm(selected);
                }
            };

            // 新建配置
            btnNewProfile.Click += (s, e) =>
            {
                string name = PromptDialog.Show("请输入新配置名称:", "新建配置", "新转发配置");
                if (!string.IsNullOrWhiteSpace(name))
                {
                    var p = new GostProfile { Name = name.Trim() };
                    p.CommandLine = GostCliParser.BuildFullCommandLine(p);
                    _profileManager.Data.Profiles.Add(p);
                    _profileManager.Data.ActiveProfileId = p.Id;
                    _profileManager.Save();
                    LoadProfilesToUi();
                }
            };

            // 保存配置
            btnSaveProfile.Click += (s, e) =>
            {
                // 无任何配置时，保存即创建首个方案
                if (_profileManager.Data.Profiles.Count == 0)
                {
                    string name = PromptDialog.Show("请输入配置名称:", "保存配置", "新转发配置");
                    if (string.IsNullOrWhiteSpace(name)) return;
                    var p = new GostProfile { Name = name.Trim() };
                    p.CommandLine = GostCliParser.BuildFullCommandLine(p);
                    _profileManager.Data.Profiles.Add(p);
                    _profileManager.Data.ActiveProfileId = p.Id;
                    LoadProfilesToUi();
                }
                SaveCurrentFormToProfile();
                _profileManager.Save();
                AppendLog("已成功保存当前配置。", Color.LightGreen);
            };

            // 删除配置
            btnDeleteProfile.Click += (s, e) =>
            {
                if (_profileManager.Data.Profiles.Count == 0)
                {
                    MessageBox.Show("当前没有可删除的配置方案。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var current = cboProfiles.SelectedItem as GostProfile;
                if (current != null)
                {
                    var dr = MessageBox.Show(string.Format("确认删除配置 [{0}] 吗？", current.Name), "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (dr == DialogResult.Yes)
                    {
                        _profileManager.Data.Profiles.Remove(current);
                        _profileManager.Data.ActiveProfileId = _profileManager.Data.Profiles.Count > 0 ? _profileManager.Data.Profiles[0].Id : null;
                        _profileManager.Save();
                        LoadProfilesToUi();
                    }
                }
            };

            // 解析 CLI 按钮
            btnParseCli.Click += (s, e) =>
            {
                ParseCommandLineInput();
            };

            // 复制 CLI 按钮
            btnCopyCli.Click += (s, e) =>
            {
                string text = txtCommandLine.Text.Trim();
                if (!string.IsNullOrEmpty(text))
                {
                    Clipboard.SetText(text);
                    AppendLog("已复制命令行到剪贴板。", Color.LightSkyBlue);
                }
            };

            // 参数表单改变时同步组装命令行
            EventHandler formFieldChanged = (s, e) =>
            {
                if (_isUpdatingUi) return;
                SyncFormToCommandLineText();
            };

            cboListenProto.TextChanged += formFieldChanged;
            txtListenAddr.TextChanged += formFieldChanged;
            txtTargetAddr.TextChanged += formFieldChanged;
            cboForwardProto.TextChanged += formFieldChanged;
            txtForwardServer.TextChanged += formFieldChanged;
            txtAuthParam.TextChanged += formFieldChanged;
            txtExtraArgs.TextChanged += formFieldChanged;

            // 启动 / 停止连接
            btnToggleConnect.Click += (s, e) => ToggleConnection();

            // 清空日志
            btnClearLog.Click += (s, e) => rtbLog.Clear();

            // 进程输出事件
            _processManager.OnOutputReceived += (line, isError) =>
            {
                this.BeginInvoke(new Action(() =>
                {
                    AppendLog(line, isError ? Color.LightCoral : Color.FromArgb(220, 220, 220));
                }));
            };

            _processManager.OnStatusChanged += (isRunning) =>
            {
                this.BeginInvoke(new Action(() =>
                {
                    UpdateConnectButtonState(isRunning);
                }));
            };

            // 最小化到托盘处理
            this.FormClosing += (s, e) =>
            {
                if (chkMinimizeToTray.Checked && e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    this.Hide();
                    notifyIcon.ShowBalloonTip(2000, "GOST 转发连接器", "程序已最小化到系统托盘，后台持续转发中。", ToolTipIcon.Info);
                }
                else
                {
                    ExitApplication();
                }
            };
        }

        private void LoadProfilesToUi()
        {
            _isUpdatingUi = true;
            try
            {
                cboProfiles.Items.Clear();
                foreach (var p in _profileManager.Data.Profiles)
                {
                    cboProfiles.Items.Add(p);
                }

                var active = _profileManager.GetActiveProfile();
                if (active != null)
                {
                    cboProfiles.SelectedItem = active;
                    BindProfileToForm(active);
                }
                else
                {
                    BindProfileToForm(null);
                }
            }
            finally
            {
                _isUpdatingUi = false;
            }
        }

        private void BindProfileToForm(GostProfile p)
        {
            if (p == null) p = new GostProfile();

            _isUpdatingUi = true;
            try
            {
                cboListenProto.Text = p.ListenProtocol ?? "tcp";
                txtListenAddr.Text = p.ListenAddress ?? "";
                txtTargetAddr.Text = p.TargetAddress ?? "";

                cboForwardProto.Text = p.ForwardProtocol ?? "relay+grpc";
                txtForwardServer.Text = p.ForwardServer ?? "";
                txtAuthParam.Text = p.AuthParam ?? "";
                txtExtraArgs.Text = p.ExtraArgs ?? "";

                txtCommandLine.Text = string.IsNullOrWhiteSpace(p.CommandLine) && string.IsNullOrWhiteSpace(p.TargetAddress)
                    ? BuildCommandLineTemplate(p)
                    : GostCliParser.BuildFullCommandLine(p);
            }
            finally
            {
                _isUpdatingUi = false;
            }
        }

        /// <summary>
        /// 空配置的占位命令行：仅展示协议骨架，地址部分留空待填写
        /// </summary>
        private static string BuildCommandLineTemplate(GostProfile p)
        {
            string listenProto = string.IsNullOrWhiteSpace(p.ListenProtocol) ? "tcp" : p.ListenProtocol.Trim();
            string forwardProto = string.IsNullOrWhiteSpace(p.ForwardProtocol) ? "relay+grpc" : p.ForwardProtocol.Trim();
            return string.Format("gost -L {0}://<本地地址>/<目标地址> -F {1}://<服务器地址>", listenProto, forwardProto);
        }

        private void SyncFormToCommandLineText()
        {
            var temp = new GostProfile
            {
                ListenProtocol = cboListenProto.Text.Trim(),
                ListenAddress = txtListenAddr.Text.Trim(),
                TargetAddress = txtTargetAddr.Text.Trim(),
                ForwardProtocol = cboForwardProto.Text.Trim(),
                ForwardServer = txtForwardServer.Text.Trim(),
                AuthParam = txtAuthParam.Text.Trim(),
                ExtraArgs = txtExtraArgs.Text.Trim()
            };

            string cmd = GostCliParser.BuildFullCommandLine(temp);
            txtCommandLine.Text = cmd;
        }

        private void ParseCommandLineInput()
        {
            string raw = txtCommandLine.Text.Trim();
            if (string.IsNullOrEmpty(raw))
            {
                MessageBox.Show("请先在文本框中输入或粘贴 gost 命令行。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var parsed = GostCliParser.Parse(raw);
            _isUpdatingUi = true;
            try
            {
                cboListenProto.Text = parsed.ListenProtocol;
                txtListenAddr.Text = parsed.ListenAddress;
                txtTargetAddr.Text = parsed.TargetAddress;
                cboForwardProto.Text = parsed.ForwardProtocol;
                txtForwardServer.Text = parsed.ForwardServer;
                txtAuthParam.Text = parsed.AuthParam;
                txtExtraArgs.Text = parsed.ExtraArgs;
            }
            finally
            {
                _isUpdatingUi = false;
            }

            AppendLog(string.Format("命令行解析成功: 监听 {0}://{1}/{2} -> 转发 {3}://{4}",
                parsed.ListenProtocol, parsed.ListenAddress, parsed.TargetAddress,
                parsed.ForwardProtocol, parsed.ForwardServer), Color.LightCyan);
        }

        private void SaveCurrentFormToProfile()
        {
            var cur = cboProfiles.SelectedItem as GostProfile;
            if (cur == null) return;

            cur.ListenProtocol = cboListenProto.Text.Trim();
            cur.ListenAddress = txtListenAddr.Text.Trim();
            cur.TargetAddress = txtTargetAddr.Text.Trim();
            cur.ForwardProtocol = cboForwardProto.Text.Trim();
            cur.ForwardServer = txtForwardServer.Text.Trim();
            cur.AuthParam = txtAuthParam.Text.Trim();
            cur.ExtraArgs = txtExtraArgs.Text.Trim();
            cur.CommandLine = txtCommandLine.Text.Trim();
        }

        private void ToggleConnection()
        {
            if (_processManager.IsRunning)
            {
                AppendLog("正在断开 gost 连接...", Color.Orange);
                _processManager.Stop();
            }
            else
            {
                SaveCurrentFormToProfile();
                _profileManager.Save();

                string argsToRun = "";
                if (chkUseRawCli.Checked)
                {
                    string raw = txtCommandLine.Text.Trim();
                    var tokens = GostCliParser.Tokenize(raw);
                    int start = 0;
                    if (tokens.Count > 0 && (tokens[0].Equals("gost", StringComparison.OrdinalIgnoreCase) || tokens[0].EndsWith("gost.exe", StringComparison.OrdinalIgnoreCase)))
                    {
                        start = 1;
                    }
                    if (tokens.Count > start)
                    {
                        argsToRun = string.Join(" ", tokens.GetRange(start, tokens.Count - start).ToArray());
                    }
                }
                else
                {
                    var cur = cboProfiles.SelectedItem as GostProfile;
                    argsToRun = GostCliParser.BuildArguments(cur);
                }

                if (string.IsNullOrWhiteSpace(argsToRun))
                {
                    MessageBox.Show("参数不能为空，请配置或输入命令行后重试。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                AppendLog("==================================================", Color.Gray);
                AppendLog("正在启动: gost " + argsToRun, Color.Yellow);

                string error;
                if (!_processManager.Start(argsToRun, out error))
                {
                    AppendLog("启动失败: " + error, Color.Red);
                    MessageBox.Show("启动失败: " + error, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    AppendLog("gost 进程已在后台成功启动。", Color.LightGreen);
                }
            }
        }

        private void UpdateConnectButtonState(bool isRunning)
        {
            if (isRunning)
            {
                btnToggleConnect.Text = "🛑 断开连接";
                btnToggleConnect.BackColor = Color.FromArgb(196, 43, 28); // 红色
                lblStatusDot.ForeColor = Color.FromArgb(16, 124, 65); // 绿色圆点
                lblStatusText.Text = "运行中";
                lblStatusText.ForeColor = Color.FromArgb(16, 124, 65);
                trayItemToggle.Text = "断开连接";
                notifyIcon.Text = "GOST 转发连接器 - 运行中";
            }
            else
            {
                btnToggleConnect.Text = "🚀 启动连接";
                btnToggleConnect.BackColor = Color.FromArgb(16, 124, 65); // 绿色
                lblStatusDot.ForeColor = Color.Gray;
                lblStatusText.Text = "未连接";
                lblStatusText.ForeColor = Color.Black;
                trayItemToggle.Text = "启动连接";
                notifyIcon.Text = "GOST 转发连接器 - 未连接";
            }
        }

        private void AppendLog(string message, Color color)
        {
            if (rtbLog.IsDisposed) return;

            string time = DateTime.Now.ToString("HH:mm:ss");
            string line = string.Format("[{0}] {1}\r\n", time, message);

            rtbLog.SelectionStart = rtbLog.TextLength;
            rtbLog.SelectionLength = 0;
            rtbLog.SelectionColor = color;
            rtbLog.AppendText(line);
            rtbLog.SelectionColor = rtbLog.ForeColor;

            if (chkAutoScroll.Checked)
            {
                rtbLog.ScrollToCaret();
            }
        }

        private void RestoreFromTray()
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.BringToFront();
            this.Activate();
        }

        private void ExitApplication()
        {
            notifyIcon.Visible = false;
            _processManager.Dispose();
            Application.Exit();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_processManager != null) _processManager.Dispose();
                if (notifyIcon != null) notifyIcon.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// 轻量输入提示框
    /// </summary>
    public static class PromptDialog
    {
        public static string Show(string text, string caption, string defaultValue = "")
        {
            Form prompt = new Form()
            {
                Width = 360,
                Height = 160,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                Text = caption,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false
            };
            Label textLabel = new Label() { Left = 20, Top = 15, Text = text, AutoSize = true };
            TextBox textBox = new TextBox() { Left = 20, Top = 40, Width = 300, Text = defaultValue };
            Button confirmation = new Button() { Text = "确定", Left = 160, Width = 75, Top = 75, DialogResult = DialogResult.OK };
            Button cancel = new Button() { Text = "取消", Left = 245, Width = 75, Top = 75, DialogResult = DialogResult.Cancel };

            confirmation.Click += (sender, e) => { prompt.Close(); };
            cancel.Click += (sender, e) => { prompt.Close(); };

            prompt.Controls.Add(textBox);
            prompt.Controls.Add(confirmation);
            prompt.Controls.Add(cancel);
            prompt.Controls.Add(textLabel);
            prompt.AcceptButton = confirmation;
            prompt.CancelButton = cancel;

            return prompt.ShowDialog() == DialogResult.OK ? textBox.Text : "";
        }
    }
}
