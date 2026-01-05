using System;
using System.Drawing;
using System.Windows.Forms;
using BroadbandDataLinkHMI.Managers;
using BroadbandDataLinkHMI.Models;

namespace BroadbandDataLinkHMI.Controls
{
    public partial class ucCommunication : UserControl
    {
        private CommunicationManager commManager;
        private NetworkManager networkManager;
        
        private Timer updateTimer;
        private int sendProgress;

        public ucCommunication()
        {
            InitializeComponent();
            InitializeControls();
            SetupEventHandlers();
        }

        private void InitializeControls()
        {
            this.BackColor = Color.FromArgb(30, 30, 30);
            
            // 创建通信管理器
            commManager = new CommunicationManager();
            networkManager = new NetworkManager();
            
            // 设置定时器
            updateTimer = new Timer();
            updateTimer.Interval = 500;
            updateTimer.Tick += OnUpdateTimer;
            
            CreateLayout();
        }

        private void CreateLayout()
        {
            // 主布局
            TableLayoutPanel mainLayout = new TableLayoutPanel();
            mainLayout.Dock = DockStyle.Fill;
            mainLayout.ColumnCount = 2;
            mainLayout.RowCount = 3;
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 200F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 200F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            
            // 话音通信组
            GroupBox voiceGroup = CreateVoiceGroup();
            mainLayout.Controls.Add(voiceGroup, 0, 0);
            
            // 数据传输组
            GroupBox dataGroup = CreateDataGroup();
            mainLayout.Controls.Add(dataGroup, 1, 0);
            
            // 通信参数组
            GroupBox paramGroup = CreateParameterGroup();
            mainLayout.Controls.Add(paramGroup, 0, 1);
            
            // 状态监控组
            GroupBox statusGroup = CreateStatusGroup();
            mainLayout.Controls.Add(statusGroup, 1, 1);
            
            // 日志显示
            RichTextBox logBox = CreateLogBox();
            mainLayout.Controls.Add(logBox, 0, 2);
            mainLayout.SetColumnSpan(logBox, 2);
            
            this.Controls.Add(mainLayout);
        }

        private GroupBox CreateVoiceGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "话音通信";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);
            
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 4;
            
            // 音频设备选择
            layout.Controls.Add(new Label() { Text = "音频设备:", ForeColor = Color.White }, 0, 0);
            ComboBox audioDevices = new ComboBox();
            audioDevices.Items.AddRange(new string[] { "默认设备", "麦克风", "线路输入" });
            audioDevices.SelectedIndex = 0;
            audioDevices.Dock = DockStyle.Fill;
            layout.Controls.Add(audioDevices, 1, 0);
            
            // 音频编码
            layout.Controls.Add(new Label() { Text = "编码格式:", ForeColor = Color.White }, 0, 1);
            ComboBox codecs = new ComboBox();
            codecs.Items.AddRange(new string[] { "G.711", "G.729", "AMR" });
            codecs.SelectedIndex = 0;
            codecs.Dock = DockStyle.Fill;
            layout.Controls.Add(codecs, 1, 1);
            
            // 音量控制
            layout.Controls.Add(new Label() { Text = "音量:", ForeColor = Color.White }, 0, 2);
            TrackBar volumeBar = new TrackBar();
            volumeBar.Minimum = 0;
            volumeBar.Maximum = 100;
            volumeBar.Value = 50;
            volumeBar.Dock = DockStyle.Fill;
            layout.Controls.Add(volumeBar, 1, 2);
            
            // 控制按钮
            Panel buttonPanel = new Panel();
            buttonPanel.Dock = DockStyle.Fill;
            
            Button startVoiceBtn = new Button();
            startVoiceBtn.Text = "开始通话";
            startVoiceBtn.BackColor = Color.FromArgb(0, 150, 136);
            startVoiceBtn.ForeColor = Color.White;
            startVoiceBtn.Click += OnStartVoiceClick;
            startVoiceBtn.Dock = DockStyle.Left;
            startVoiceBtn.Width = 80;
            
            Button stopVoiceBtn = new Button();
            stopVoiceBtn.Text = "停止通话";
            stopVoiceBtn.BackColor = Color.FromArgb(244, 67, 54);
            stopVoiceBtn.ForeColor = Color.White;
            stopVoiceBtn.Click += OnStopVoiceClick;
            stopVoiceBtn.Dock = DockStyle.Right;
            stopVoiceBtn.Width = 80;
            
            buttonPanel.Controls.Add(startVoiceBtn);
            buttonPanel.Controls.Add(stopVoiceBtn);
            layout.Controls.Add(buttonPanel, 0, 3);
            layout.SetColumnSpan(buttonPanel, 2);
            
            group.Controls.Add(layout);
            return group;
        }

        private GroupBox CreateDataGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "数据传输";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);
            
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 5;
            
            // 数据类型选择
            layout.Controls.Add(new Label() { Text = "数据类型:", ForeColor = Color.White }, 0, 0);
            ComboBox dataTypes = new ComboBox();
            dataTypes.Items.AddRange(new string[] { "格式化消息", "原始数据", "视频流", "图像" });
            dataTypes.SelectedIndex = 0;
            dataTypes.Dock = DockStyle.Fill;
            layout.Controls.Add(dataTypes, 1, 0);
            
            // 目标节点
            layout.Controls.Add(new Label() { Text = "目标节点:", ForeColor = Color.White }, 0, 1);
            ComboBox targetNodes = new ComboBox();
            targetNodes.Dock = DockStyle.Fill;
            LoadTargetNodes(targetNodes);
            layout.Controls.Add(targetNodes, 1, 1);
            
            // 数据大小
            layout.Controls.Add(new Label() { Text = "数据大小:", ForeColor = Color.White }, 0, 2);
            TextBox dataSize = new TextBox();
            dataSize.Text = "1024 KB";
            dataSize.Dock = DockStyle.Fill;
            layout.Controls.Add(dataSize, 1, 2);
            
            // 传输进度
            layout.Controls.Add(new Label() { Text = "传输进度:", ForeColor = Color.White }, 0, 3);
            ProgressBar progressBar = new ProgressBar();
            progressBar.Dock = DockStyle.Fill;
            progressBar.Style = ProgressBarStyle.Continuous;
            layout.Controls.Add(progressBar, 1, 3);
            
            // 控制按钮
            Panel buttonPanel = new Panel();
            buttonPanel.Dock = DockStyle.Fill;
            
            Button sendBtn = new Button();
            sendBtn.Text = "发送数据";
            sendBtn.BackColor = Color.FromArgb(33, 150, 243);
            sendBtn.ForeColor = Color.White;
            sendBtn.Click += OnSendDataClick;
            sendBtn.Dock = DockStyle.Left;
            sendBtn.Width = 80;
            
            Button cancelBtn = new Button();
            cancelBtn.Text = "取消发送";
            cancelBtn.BackColor = Color.FromArgb(158, 158, 158);
            cancelBtn.ForeColor = Color.White;
            cancelBtn.Click += OnCancelSendClick;
            cancelBtn.Dock = DockStyle.Right;
            cancelBtn.Width = 80;
            
            buttonPanel.Controls.Add(sendBtn);
            buttonPanel.Controls.Add(cancelBtn);
            layout.Controls.Add(buttonPanel, 0, 4);
            layout.SetColumnSpan(buttonPanel, 2);
            
            group.Controls.Add(layout);
            return group;
        }

        private GroupBox CreateParameterGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "通信参数";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);
            
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 6;
            
            // 通信频率
            layout.Controls.Add(new Label() { Text = "通信频率:", ForeColor = Color.White }, 0, 0);
            ComboBox frequencies = new ComboBox();
            frequencies.Items.AddRange(new string[] { "2400MHz", "5800MHz", "Ku频段" });
            frequencies.SelectedIndex = 0;
            frequencies.Dock = DockStyle.Fill;
            layout.Controls.Add(frequencies, 1, 0);
            
            // 发送速率
            layout.Controls.Add(new Label() { Text = "发送速率:", ForeColor = Color.White }, 0, 1);
            ComboBox baudRates = new ComboBox();
            baudRates.Items.AddRange(new string[] { "9600", "19200", "38400", "57600", "115200" });
            baudRates.SelectedIndex = 4;
            baudRates.Dock = DockStyle.Fill;
            layout.Controls.Add(baudRates, 1, 1);
            
            // 发送周期
            layout.Controls.Add(new Label() { Text = "发送周期(ms):", ForeColor = Color.White }, 0, 2);
            NumericUpDown sendInterval = new NumericUpDown();
            sendInterval.Minimum = 10;
            sendInterval.Maximum = 10000;
            sendInterval.Value = 100;
            sendInterval.Dock = DockStyle.Fill;
            layout.Controls.Add(sendInterval, 1, 2);
            
            // 数据包大小
            layout.Controls.Add(new Label() { Text = "数据包大小:", ForeColor = Color.White }, 0, 3);
            ComboBox packetSizes = new ComboBox();
            packetSizes.Items.AddRange(new string[] { "256", "512", "1024", "2048" });
            packetSizes.SelectedIndex = 2;
            packetSizes.Dock = DockStyle.Fill;
            layout.Controls.Add(packetSizes, 1, 3);
            
            // 重试次数
            layout.Controls.Add(new Label() { Text = "重试次数:", ForeColor = Color.White }, 0, 4);
            NumericUpDown retryCount = new NumericUpDown();
            retryCount.Minimum = 0;
            retryCount.Maximum = 10;
            retryCount.Value = 3;
            retryCount.Dock = DockStyle.Fill;
            layout.Controls.Add(retryCount, 1, 4);
            
            // 应用参数按钮
            Button applyBtn = new Button();
            applyBtn.Text = "应用参数";
            applyBtn.BackColor = Color.FromArgb(76, 175, 80);
            applyBtn.ForeColor = Color.White;
            applyBtn.Click += OnApplyParametersClick;
            applyBtn.Dock = DockStyle.Fill;
            layout.Controls.Add(applyBtn, 0, 5);
            layout.SetColumnSpan(applyBtn, 2);
            
            group.Controls.Add(layout);
            return group;
        }

        private GroupBox CreateStatusGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "状态监控";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);
            
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 5;
            
            // 连接状态
            layout.Controls.Add(new Label() { Text = "连接状态:", ForeColor = Color.White }, 0, 0);
            Panel statusPanel = new Panel();
            statusPanel.BackColor = Color.Red;
            statusPanel.Dock = DockStyle.Fill;
            layout.Controls.Add(statusPanel, 1, 0);
            
            // 发送速率
            layout.Controls.Add(new Label() { Text = "发送速率(Mbps):", ForeColor = Color.White }, 0, 1);
            Label sendRate = new Label();
            sendRate.Text = "95.2";
            sendRate.ForeColor = Color.Lime;
            sendRate.Dock = DockStyle.Fill;
            layout.Controls.Add(sendRate, 1, 1);
            
            // 接收速率
            layout.Controls.Add(new Label() { Text = "接收速率(Mbps):", ForeColor = Color.White }, 0, 2);
            Label recvRate = new Label();
            recvRate.Text = "87.6";
            recvRate.ForeColor = Color.Lime;
            recvRate.Dock = DockStyle.Fill;
            layout.Controls.Add(recvRate, 1, 2);
            
            // 信号强度
            layout.Controls.Add(new Label() { Text = "信号强度(dBm):", ForeColor = Color.White }, 0, 3);
            Label signalStrength = new Label();
            signalStrength.Text = "-45.5";
            signalStrength.ForeColor = Color.Lime;
            signalStrength.Dock = DockStyle.Fill;
            layout.Controls.Add(signalStrength, 1, 3);
            
            // 误码率
            layout.Controls.Add(new Label() { Text = "误码率:", ForeColor = Color.White }, 0, 4);
            Label errorRate = new Label();
            errorRate.Text = "1.2E-5";
            errorRate.ForeColor = Color.Lime;
            errorRate.Dock = DockStyle.Fill;
            layout.Controls.Add(errorRate, 1, 4);
            
            group.Controls.Add(layout);
            return group;
        }

        private RichTextBox CreateLogBox()
        {
            RichTextBox logBox = new RichTextBox();
            logBox.Dock = DockStyle.Fill;
            logBox.BackColor = Color.FromArgb(20, 20, 20);
            logBox.ForeColor = Color.LightGray;
            logBox.Font = new Font("Consolas", 9F);
            logBox.ReadOnly = true;
            logBox.ScrollBars = RichTextBoxScrollBars.Vertical;
            
            // 添加示例日志
            logBox.AppendText($"[{DateTime.Now:HH:mm:ss}] 系统初始化完成\n");
            logBox.AppendText($"[{DateTime.Now:HH:mm:ss}] 通信管理器已启动\n");
            logBox.AppendText($"[{DateTime.Now:HH:mm:ss}] 等待建立连接...\n");
            
            return logBox;
        }

        private void LoadTargetNodes(ComboBox comboBox)
        {
            foreach (var node in networkManager.Nodes)
            {
                comboBox.Items.Add($"{node.NodeName} ({node.NodeId})");
            }
            if (comboBox.Items.Count > 0)
                comboBox.SelectedIndex = 0;
        }

        private void SetupEventHandlers()
        {
            commManager.DataReceived += OnDataReceived;
            commManager.ConnectionStatusChanged += OnConnectionStatusChanged;
        }

        private void OnStartVoiceClick(object sender, EventArgs e)
        {
            AddLog("开始话音通信");
            // 实现话音通信逻辑
        }

        private void OnStopVoiceClick(object sender, EventArgs e)
        {
            AddLog("停止话音通信");
            // 实现停止话音通信逻辑
        }

        private void OnSendDataClick(object sender, EventArgs e)
        {
            AddLog("开始发送数据");
            sendProgress = 0;
            updateTimer.Start();
            
            // 模拟数据发送
            Task.Run(() => 
            {
                for (int i = 0; i <= 100; i += 10)
                {
                    sendProgress = i;
                    Thread.Sleep(200);
                }
                updateTimer.Stop();
                AddLog("数据发送完成");
            });
        }

        private void OnCancelSendClick(object sender, EventArgs e)
        {
            AddLog("取消数据发送");
            updateTimer.Stop();
            sendProgress = 0;
        }

        private void OnApplyParametersClick(object sender, EventArgs e)
        {
            AddLog("应用通信参数");
            // 实现参数应用逻辑
        }

        private void OnUpdateTimer(object sender, EventArgs e)
        {
            // 更新进度条
            foreach (Control control in this.Controls)
            {
                if (control is TableLayoutPanel panel)
                {
                    foreach (Control child in panel.Controls)
                    {
                        if (child is GroupBox group && group.Text == "数据传输")
                        {
                            foreach (Control ctrl in group.Controls)
                            {
                                if (ctrl is TableLayoutPanel table)
                                {
                                    foreach (Control item in table.Controls)
                                    {
                                        if (item is ProgressBar progressBar)
                                        {
                                            progressBar.Value = sendProgress;
                                            break;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        private void OnDataReceived(object sender, DataReceivedEventArgs e)
        {
            AddLog($"接收到数据: {e.Data.Length} 字节");
        }

        private void OnConnectionStatusChanged(object sender, ConnectionStatusChangedEventArgs e)
        {
            AddLog(e.IsConnected ? "已连接" : $"连接断开: {e.ErrorMessage}");
        }

        private void AddLog(string message)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => AddLog(message)));
                return;
            }
            
            foreach (Control control in this.Controls)
            {
                if (control is TableLayoutPanel panel)
                {
                    foreach (Control child in panel.Controls)
                    {
                        if (child is RichTextBox logBox)
                        {
                            logBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}\n");
                            logBox.SelectionStart = logBox.Text.Length;
                            logBox.ScrollToCaret();
                            break;
                        }
                    }
                }
            }
        }
    }
}