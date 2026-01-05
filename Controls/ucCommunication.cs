using BroadbandDataLinkHMI.Managers;
using BroadbandDataLinkHMI.Models;
using System;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BroadbandDataLinkHMI.Controls
{
    public partial class ucCommunication : UserControl
    {
        private CommunicationManager commManager;
        private NetworkManager networkManager;

        private System.Windows.Forms.Timer updateTimer;
        private int sendProgress;
        // UDP 资源
        private UdpClient _udpTx, _udpRx;
        private IPEndPoint _remoteEP;
        private const int LOCAL_PORT = 5002;
        private const string REMOTE_IP = "127.0.0.1";
        private const int REMOTE_PORT = 5002;

        // 速率相关
        private System.Windows.Forms.Timer _rateTimer;
        private long _txBits = 0, _rxBits = 0;
        private DateTime _rateLastTick = DateTime.Now;

        // 界面引用（CreateUdpGroup 里赋值）
        private Label _lblTxRate, _lblRxRate;
        private Button _btnRate;
        private bool _rateRunning = false;   // 按钮状态
        private uint totalBits = 0;      // 总比特
        private uint seconds = 0;      // 已过秒数
        private System.Windows.Forms.Timer timer;
        private long _totalTxBits = 0;
        private long _totalRxBits = 0;
        private int _seconds = 0;
        private System.Windows.Forms.Timer _secTimer;
        private TextBox _txSec;   // 已过秒数框
        private TextBox _txBitsBox;  // 累计比特框

        public ucCommunication()
        {
            InitializeComponent();
            InitializeControls();
            SetupEventHandlers();
        }
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        /// <summary> 
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        }
        private void InitializeControls()
        {
            this.BackColor = Color.FromArgb(30, 30, 30);

            // 创建通信管理器
            commManager = new CommunicationManager();
            networkManager = new NetworkManager();

            // 设置定时器
            updateTimer = new System.Windows.Forms.Timer();
            updateTimer.Interval = 500;
            updateTimer.Tick += OnUpdateTimer;

            CreateLayout();
        }

        //=============通信控制界面设计=============================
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
            //mainLayout.SetColumnSpan(logBox, 2);

            // udp组
            GroupBox udpGroup = CreateUdpGroup();
            mainLayout.Controls.Add(udpGroup, 1, 2);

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

        // udp通信
        private GroupBox CreateUdpGroup()
        {
            #region 外壳
            GroupBox group = new GroupBox();
            group.Text = "UDP通信";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 9;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            #endregion

            #region 原状态区（误码率写死）
            Label lblStat = new Label() { Text = "连接状态:", ForeColor = Color.White };
            Panel led = new Panel() { BackColor = Color.Red, Dock = DockStyle.Fill };
            layout.Controls.Add(lblStat, 0, 0); layout.Controls.Add(led, 1, 0);

            Label lblSend = new Label() { Text = "发送速率(Mbps):", ForeColor = Color.White };
            _lblTxRate = new Label() { Text = "0.00", ForeColor = Color.Lime, Dock = DockStyle.Fill };
            layout.Controls.Add(lblSend, 0, 1); layout.Controls.Add(_lblTxRate, 1, 1);

            Label lblRecv = new Label() { Text = "接收速率(Mbps):", ForeColor = Color.White };
            _lblRxRate = new Label() { Text = "0.00", ForeColor = Color.Lime, Dock = DockStyle.Fill };
            layout.Controls.Add(lblRecv, 0, 2); layout.Controls.Add(_lblRxRate, 1, 2);

            Label lblErr = new Label() { Text = "误码率:", ForeColor = Color.White };
            Label valErr = new Label() { Text = "1.2E-5", ForeColor = Color.Lime, Dock = DockStyle.Fill };
            layout.Controls.Add(lblErr, 0, 3); layout.Controls.Add(valErr, 1, 3);
            #endregion

            #region 新增速率统计按钮
            _btnRate = new Button()
            {
                Text = "开始统计",
                Dock = DockStyle.Fill,
                BackColor = Color.LightGray,
                ForeColor = Color.Black
            };
            layout.Controls.Add(_btnRate, 0, 10);
            layout.SetColumnSpan(_btnRate, 2);
            _btnRate.Click += OnRateBtnClick;   // 外部实现
            #endregion

            #region 收发内容显示
            Label lblSent = new Label() { Text = "已发送:", ForeColor = Color.White };
            TextBox txShowSent = new TextBox()
            {
                ReadOnly = true,
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.White
            };
            layout.Controls.Add(lblSent, 0, 5); layout.Controls.Add(txShowSent, 1, 5);

            Label lblRecvTxt = new Label() { Text = "已接收:", ForeColor = Color.White };
            TextBox txShowRecv = new TextBox()
            {
                ReadOnly = true,
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.White
            };
            layout.Controls.Add(lblRecvTxt, 0, 6); layout.Controls.Add(txShowRecv, 1, 6);
            #endregion

            #region 发送编辑区
            Label lblEdit = new Label() { Text = "发送内容:", ForeColor = Color.White };
            TextBox txSend = new TextBox()
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            Button btnSend = new Button()
            {
                Text = "发送",
                Dock = DockStyle.Right,
                Width = 60,
                BackColor = Color.LightGray,
                ForeColor = Color.Black
            };
            Panel sendLine = new Panel(); sendLine.Dock = DockStyle.Fill;
            sendLine.Controls.Add(txSend); sendLine.Controls.Add(btnSend);
            layout.Controls.Add(lblEdit, 0, 7); layout.Controls.Add(sendLine, 1, 7);
            group.Controls.Add(layout);
            // === 累计比特数 & 已过秒数 ===
            // 累计比特
            Label lblBits = new Label() { Text = "累计比特:", ForeColor = Color.White };
            TextBox txBits = new TextBox()
            {
                ReadOnly = true,
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.White
            };
            layout.Controls.Add(lblBits, 0, 8);
            layout.Controls.Add(txBits, 1, 8);

            // 已过秒数
            Label lblSec = new Label() { Text = "已过秒数:", ForeColor = Color.White };
            TextBox txSec = new TextBox()
            {
                ReadOnly = true,
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.White
            };
            layout.Controls.Add(lblSec, 0, 9);
            layout.Controls.Add(txSec, 1, 9);
            #endregion

            #region 按钮事件绑定

            btnSend.Click += (_, __) =>
            {
                if (string.IsNullOrWhiteSpace(txSend.Text)) return;
                SendUdp(txSend.Text);                     // 调用类级发送函数
                txShowSent.Text = txSend.Text;            // 显示已发
            };
            #endregion

            #region 启动接收
            StartUdpReceiver(rx => txShowRecv.Text = rx); // 收到即显示
            #endregion

            return group;
        }
        //==========================================================================
        /// <summary>
        /// 发送 UDP 数据，同时累计发送比特数用于速率计算
        /// </summary>
        public void SendUdp(string text)
        {
            if (_udpTx == null) return;
            byte[] data = Encoding.UTF8.GetBytes(text);
            try
            {
                _udpTx.Send(data, data.Length, _remoteEP);
                totalBits += (uint)data.Length * 8;   // 累加发送比特
            }
            catch (Exception ex)
            {
                MessageBox.Show("发送失败：" + ex.Message, "UDP");
            }
        }

        /// <summary>
        /// 启动后台接收线程，收到数据时回调 onReceive
        /// </summary>
        public void StartUdpReceiver(Action<string> onReceive)
        {
            _udpRx = new UdpClient(LOCAL_PORT);
            Task.Run(() =>
            {
                IPEndPoint anyEP = new IPEndPoint(IPAddress.Any, 0);
                while (true)
                {
                    try
                    {
                        byte[] data = _udpRx.Receive(ref anyEP);
                        totalBits += (uint)data.Length * 8;
                        string txt = Encoding.UTF8.GetString(data);
                        this.BeginInvoke(onReceive, txt);
                    }
                    catch { /* 忽略异常 */ }
                }
            });
        }

        private void OnRateBtnClick(object sender, EventArgs e)
        {
            totalBits = 0; seconds = 0;
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 1000;
            timer.Tick += (_, __) =>
            {
                seconds++;
                _txSec = new TextBox();
                _txBitsBox = new TextBox();
                _txSec.Text = seconds.ToString();
                _txBitsBox.Text = totalBits.ToString();
                double rate = totalBits / 1e6 / seconds;   // Mbps
                _lblTxRate.Text = rate.ToString("F2");
                _lblRxRate.Text = rate.ToString("F2");
            };
            timer.Start();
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
            //commManager.DataReceived += OnDataReceived;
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
                    System.Threading.Thread.Sleep(200);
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
#endregion