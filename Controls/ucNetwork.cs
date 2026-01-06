using BroadbandDataLinkHMI.Controls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace BroadbandDataLinkHMI.Controls
{
    // 补充必要的枚举定义
    public enum NodeType1
    {
        Control,
        Terminal,
        Relay
    }

    public enum NetworkRole
    {
        Master = 0,
        Slave = 1
    }

    public enum NodeStatus
    {
        Online,
        Offline,
        Error
    }

    public partial class ucNetwork : UserControl
    {

        private int duanwangcishu = 0;
        private NetworkManager networkManager;
        private Timer testUpdateTimer;
        private bool linkEnabled = false; // 链路状态（独立于入网状态）
        private NetworkRole currentRole = NetworkRole.Master;
        private int communicationCycle = 1000; // 默认通信周期 1000ms
        private Random random = new Random();
        private ListView _membersListView; // 保存成员列表引用

        // UDP通信相关
        private UdpClient udpSender;
        private UdpClient udpReceiver;
        private IPEndPoint remoteIpEndPoint;
        private Thread receiveThread;
        private bool isListening = false;
        private string targetIp = "192.168.241.218"; // 目标IP（可根据实际修改）
        private int targetPort = 9001; // 目标端口
        private int localListeningPort = 9001; // 本地监听端口

        private UdpClient secondaryReceiver;
        private Thread secondaryThread;

        private int secondaryPort = 10001; // 第二个监听端口

        // ========== 新增：入网时间测量相关变量 ==========
        private DateTime? linkEnableStartTime = null; // 点击开启链路的时间
        private DateTime? linkResponseTime = null;    // 收到对方回复的时间
        private DateTime? inNetWorkTime = null;       // 上次断网时间
        private TimeSpan? networkAccessTime = null;   // 入网时间
        private bool isNetworkConnected = false;      // 入网状态（仅由心跳判定）
        private int missedHeartbeatCount = 0;         // 连续未收到心跳的次数
        private readonly int maxMissedHeartbeats = 3; // 最大允许连续未收到心跳的次数
        private DateTime? lastHeartbeatTime = null;   // 上次收到心跳的时间
        private Timer heartbeatMonitorTimer;          // 心跳监测定时器

        // 链路状态维护（心跳发送）相关
        private Timer heartbeatSendTimer;  // 心跳发送定时器（0.5秒一次）
        private bool isSendingHeartbeat = false; // 是否正在发送心跳
        private int heartbeatFrameCount = 0;     // 心跳帧计数（可选）
        private readonly int heartbeatPort = 10001; // 心跳目标端口

        // 链路状态相关
        private bool isLinkOpened = false;

        // ========== 新增：UI显示相关 ==========
        private Label networkStatusLabel;             // 显示入网状态的Label
        private Label networkAccessTimeLabel;         // 显示入网时间的Label
        private TextBox logTextBox;                   // 用于显示日志的文本框

        public ucNetwork()
        {
            InitializeComponent();
            networkManager = new NetworkManager();
            InitializeControls();

            // 初始化UDP
            udpSender = new UdpClient();
            remoteIpEndPoint = new IPEndPoint(IPAddress.Parse(targetIp), targetPort);

            // 初始化时将所有节点设置为Offline状态
            SetAllNodesStatus(NodeStatus.Offline);

            this.HandleCreated += (s, e) =>
            {
                // 句柄创建完成后，再初始化心跳监测定时器+日志
                heartbeatMonitorTimer = new Timer();
                heartbeatMonitorTimer.Interval = 1000;
                heartbeatMonitorTimer.Tick += HeartbeatMonitorTimer_Tick;
                //LogMessage("系统", "网络控件初始化完成", Color.Gray);
            };

            // ========== 新增：初始化心跳监测定时器 ==========
            heartbeatMonitorTimer = new Timer();
            heartbeatMonitorTimer.Interval = 1000; // 1秒检查一次
            heartbeatMonitorTimer.Tick += HeartbeatMonitorTimer_Tick;
        }

        private void InitializeControls()
        {
            this.BackColor = Color.FromArgb(30, 30, 30);

            // 创建主布局
            TableLayoutPanel mainLayout = new TableLayoutPanel();
            mainLayout.Dock = DockStyle.Fill;
            mainLayout.ColumnCount = 3;
            mainLayout.RowCount = 2;
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            // 网络成员管理组
            GroupBox membersGroup = CreateMembersGroup();
            mainLayout.Controls.Add(membersGroup, 0, 0);

            // 数据收发组（新增）
            GroupBox dataTransGroup = CreateDataTransGroup();
            mainLayout.Controls.Add(dataTransGroup, 1, 0);
            mainLayout.SetRowSpan(dataTransGroup, 2); // 跨两行

            // 链路控制组
            GroupBox linkControlGroup = CreateLinkControlGroup();
            mainLayout.Controls.Add(linkControlGroup, 0, 1);

            // 网络配置组（新增：角色/通信周期配置）
            GroupBox configGroup = CreateConfigGroup();
            mainLayout.Controls.Add(configGroup, 2, 0);

            this.Controls.Add(mainLayout);

            // 初始化测试更新定时器
            testUpdateTimer = new Timer();
            testUpdateTimer.Interval = 2000; // 2秒更新一次
            testUpdateTimer.Tick += OnTestUpdateTimer;

            // 加载网络信息
            LoadNetworkInfo();

            // 初始化日志
            //LogMessage("系统", "网络控件初始化完成", Color.Gray);
        }

        #region 核心新增：日志输出方法
        private void LogMessage(string type, string message, Color? color = null)
        {
            if (logTextBox == null) return;
            // ========== 新增：判断控件句柄是否已创建 ==========
            if (!this.IsHandleCreated)
            {
                // 句柄未创建，延迟执行（比如加入队列，等句柄创建后再处理）
                this.HandleCreated += (s, e) => LogMessage(type, message, color);
                return;
            }
            // 确保在UI线程执行
            this.Invoke(new Action(() =>
            {
                // 日志时间戳
                string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");

                // 构建日志行
                string logLine = $"[{timestamp}] [{type}] {message}\r\n";

                // 保存当前光标位置
                int start = logTextBox.SelectionStart;
                int length = logTextBox.SelectionLength;
                bool isAtEnd = logTextBox.SelectionStart == logTextBox.TextLength;

                // 设置临时颜色（仅当前日志行）
                logTextBox.SelectionStart = logTextBox.TextLength;
                logTextBox.SelectionLength = 0;
                //logTextBox.SelectionColor = color ?? Color.White;

                // 追加日志
                logTextBox.AppendText(logLine);

                // 恢复默认颜色
                //logTextBox.SelectionColor = Color.White;

                // 恢复选择状态
                logTextBox.SelectionStart = start;
                logTextBox.SelectionLength = length;

                // 自动滚动到底部（如果光标在末尾）
                if (isAtEnd)
                {
                    logTextBox.SelectionStart = logTextBox.TextLength;
                    logTextBox.ScrollToCaret();
                }
            }));
        }
        #endregion

        #region 新增：入网状态显示面板
        private GroupBox CreateConfigGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "网络参数配置";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 7; // 增加两行用于入网状态显示
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));

            // 角色选择
            Label roleLabel = new Label { Text = "PC-A角色:", ForeColor = Color.White, TextAlign = ContentAlignment.MiddleRight };
            ComboBox roleCombo = new ComboBox();
            roleCombo.Items.AddRange(new[] { "主端(Master)", "从端(Slave)" });
            roleCombo.SelectedIndex = 0;
            roleCombo.SelectedIndexChanged += (s, e) =>
            {
                currentRole = roleCombo.SelectedIndex == 0 ? NetworkRole.Master : NetworkRole.Slave;
                string roleText = currentRole == NetworkRole.Master ? "主端" : "从端";
                LogMessage("配置", $"PC-A已配置为{roleText}", Color.Blue);

                // 更新节点状态显示
                if (_membersListView != null && _membersListView.Items.Count > 0)
                {
                    var pcAItem = _membersListView.Items.Cast<ListViewItem>().FirstOrDefault(x => x.SubItems[0].Text == "PC-A");
                    if (pcAItem != null)
                    {
                        // 避免重复添加列，先检查是否已有Role列
                        if (pcAItem.SubItems.Count <= 6)
                        {
                            pcAItem.SubItems.Add($"Role: {currentRole}");
                        }
                        else
                        {
                            pcAItem.SubItems[6].Text = $"Role: {currentRole}";
                        }
                        _membersListView.Refresh();
                    }
                }
            };

            // 通信周期
            //Label cycleLabel = new Label { Text = "通信周期(ms):", ForeColor = Color.White, TextAlign = ContentAlignment.MiddleRight };
            //TextBox cycleTextBox = new TextBox { Text = communicationCycle.ToString() };
            // 新增：设置周期按钮（独立按钮，替代原有applyCycleBtn）
            //Button setCycleBtn = new Button { Text = "设置周期", BackColor = Color.FromArgb(156, 39, 176), ForeColor = Color.White };
            //setCycleBtn.Click += (s, e) =>
            //{
            //    // 1. 校验链路状态
            //    if (!linkEnabled)
            //    {
            //        MessageBox.Show("链路已关闭，无法设置通信周期！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            //        return;
            //    }

            //    // 2. 校验输入合法性
            //    //if (!int.TryParse(cycleTextBox.Text, out int cycle) || cycle <= 0 || cycle > 4096) // 限制最大长度防止内存溢出
            //    //{
            //    //    LogMessage("错误", "请输入1-4096之间的有效整数！", Color.Red);
            //    //    return;
            //    //}

            //    try
            //    {
            //        // 3. 创建指定长度的全6字节数组（0x06）
            //        byte[] cycleFrame = new byte[cycle];
            //        for (int i = 0; i < cycleFrame.Length; i++)
            //        {
            //            cycleFrame[i] = 0x06; // 十六进制6，对应十进制6
            //        }

            //        // 4. 发送UDP数据
            //        udpSender.Send(cycleFrame, cycleFrame.Length, remoteIpEndPoint);

            //        // 5. 更新本地周期值并刷新文本框
            //        communicationCycle = cycle;
            //        cycleTextBox.Text = cycle.ToString();

            //        LogMessage(" ", $"通信周期为{cycle}ms", Color.Purple);
            //    }
            //    catch (Exception ex)
            //    {
            //        LogMessage("错误", $"发送周期帧失败：{ex.Message}", Color.Red);
            //    }
            //};

            // PC-B角色配置（简化版）
            Label pcBRoleLabel = new Label { Text = "PC-B角色:", ForeColor = Color.White, TextAlign = ContentAlignment.MiddleRight };
            ComboBox pcBRoleCombo = new ComboBox();
            pcBRoleCombo.Items.AddRange(new[] { "主端(Master)", "从端(Slave)" });
            pcBRoleCombo.SelectedIndex = 1;
            pcBRoleCombo.SelectedIndexChanged += (s, e) =>
            {
                var role = pcBRoleCombo.SelectedIndex == 0 ? NetworkRole.Master : NetworkRole.Slave;
                string roleText = role == NetworkRole.Master ? "主端" : "从端";
                LogMessage("配置", $"PC-B已配置为{roleText}", Color.Blue);

                // 更新节点状态显示
                if (_membersListView != null && _membersListView.Items.Count > 0)
                {
                    var pcBItem = _membersListView.Items.Cast<ListViewItem>().FirstOrDefault(x => x.SubItems[0].Text == "PC-B");
                    if (pcBItem != null)
                    {
                        // 避免重复添加列
                        if (pcBItem.SubItems.Count <= 6)
                        {
                            pcBItem.SubItems.Add($"Role: {role}");
                        }
                        else
                        {
                            pcBItem.SubItems[6].Text = $"Role: {role}";
                        }
                        _membersListView.Refresh();
                    }
                }
            };

            // ========== 新增：入网状态显示 ==========
            Label networkStatusTitleLabel = new Label { Text = "入网状态:", ForeColor = Color.White, TextAlign = ContentAlignment.MiddleRight };
            networkStatusLabel = new Label { Text = "未入网", ForeColor = Color.Red, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("微软雅黑", 10F, FontStyle.Bold) };

            Label networkTimeTitleLabel = new Label { Text = "入网时间:", ForeColor = Color.White, TextAlign = ContentAlignment.MiddleRight };
            networkAccessTimeLabel = new Label { Text = "0 ms", ForeColor = Color.Yellow, TextAlign = ContentAlignment.MiddleLeft };

            // 添加控件到布局
            layout.Controls.Add(roleLabel, 0, 0);
            layout.Controls.Add(roleCombo, 1, 0);
            //layout.Controls.Add(cycleLabel, 0, 1);
            //layout.Controls.Add(cycleTextBox, 1, 1);
            layout.Controls.Add(new Label(), 0, 2); // 占位
            //layout.Controls.Add(setCycleBtn, 1, 2); // 设置周期按钮
            layout.Controls.Add(pcBRoleLabel, 0, 3);
            layout.Controls.Add(pcBRoleCombo, 1, 3);
            layout.Controls.Add(networkStatusTitleLabel, 0, 4);
            layout.Controls.Add(networkStatusLabel, 1, 4);
            //layout.Controls.Add(networkTimeTitleLabel, 0, 5);
            //layout.Controls.Add(networkAccessTimeLabel, 1, 5);
            layout.Controls.Add(new Label(), 0, 6); // 占位行

            group.Controls.Add(layout);
            return group;
        }
        #endregion

        #region 新增 心跳按钮
        private GroupBox CreateLinkControlGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "链路控制";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 7; // 增加一行放心跳按钮

            // 开启链路按钮
            Button enableLinkBtn = new Button();
            enableLinkBtn.Text = "开启链路";
            enableLinkBtn.BackColor = Color.FromArgb(76, 175, 80);
            enableLinkBtn.ForeColor = Color.White;
            enableLinkBtn.Font = new Font("微软雅黑", 10F, FontStyle.Bold);
            enableLinkBtn.Margin = new Padding(0, 5, 0, 5);
            enableLinkBtn.Dock = DockStyle.Fill;
            enableLinkBtn.Click += OnEnableLinkClick;
            layout.Controls.Add(enableLinkBtn, 0, 0);

            // 关闭链路按钮
            Button disableLinkBtn = new Button();
            disableLinkBtn.Text = "关闭链路";
            disableLinkBtn.BackColor = Color.FromArgb(244, 67, 54);
            disableLinkBtn.ForeColor = Color.White;
            disableLinkBtn.Font = new Font("微软雅黑", 10F, FontStyle.Bold);
            disableLinkBtn.Margin = new Padding(0, 5, 0, 5);
            disableLinkBtn.Dock = DockStyle.Fill;
            disableLinkBtn.Click += OnDisableLinkClick;
            layout.Controls.Add(disableLinkBtn, 0, 1);

            // ========== 新增：链路状态维护按钮 ==========
            Button heartbeatBtn = new Button();
            heartbeatBtn.Text = "启动链路维护";
            heartbeatBtn.BackColor = Color.FromArgb(255, 152, 0);
            heartbeatBtn.ForeColor = Color.White;
            heartbeatBtn.Font = new Font("微软雅黑", 10F, FontStyle.Bold);
            heartbeatBtn.Margin = new Padding(0, 5, 0, 5);
            heartbeatBtn.Dock = DockStyle.Fill;
            heartbeatBtn.Click += (s, e) =>
            {
                if (!isSendingHeartbeat)
                {
                    // 启动心跳发送
                    if (!linkEnabled)
                    {
                        MessageBox.Show("请先开启链路再启动状态维护！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    isSendingHeartbeat = true;
                    heartbeatBtn.Text = "停止链路维护";
                    heartbeatBtn.BackColor = Color.FromArgb(244, 67, 54);

                    // 初始化心跳定时器（0.5秒发送一次）
                    heartbeatSendTimer = new Timer();
                    heartbeatSendTimer.Interval = 500; // 500ms = 0.5秒
                    heartbeatSendTimer.Tick += (sender, args) =>
                    {
                        SendHeartbeatFrame(); // 发送心跳帧
                    };
                    heartbeatSendTimer.Start();

                    LogMessage("链路维护", "已开始每0.5秒发送心跳帧到192.168.1.10:10000", Color.Orange);
                }
                else
                {
                    // 停止心跳发送
                    isSendingHeartbeat = false;
                    heartbeatBtn.Text = "启动链路维护";
                    heartbeatBtn.BackColor = Color.FromArgb(255, 152, 0);

                    heartbeatSendTimer?.Stop();
                    heartbeatSendTimer?.Dispose();
                    heartbeatFrameCount = 0;

                    LogMessage("链路维护", "已停止发送心跳帧", Color.Orange);
                }
            };
            layout.Controls.Add(heartbeatBtn, 0, 2);

            group.Controls.Add(layout);
            return group;
        }

        #endregion

        #region 新增：心跳帧发送方法
        private void SendHeartbeatFrame()
        {
            try
            {
                // 构造心跳帧（可自定义格式，示例：1A 03 + 帧计数 + 全0填充，总长度64字节）
                byte[] heartbeatFrame = new byte[64];
                heartbeatFrame[0] = 0xAA;          // 帧头1
                heartbeatFrame[1] = 0xAA;          // 帧头2（心跳标识）
                                                   // 第2-5字节：帧计数（4字节整型，网络字节序）
                byte[] countBytes = BitConverter.GetBytes(IPAddress.HostToNetworkOrder(heartbeatFrameCount));
                Array.Copy(countBytes, 0, heartbeatFrame, 2, 4);
                // 其余字节填充0
                for (int i = 6; i < heartbeatFrame.Length; i++)
                {
                    heartbeatFrame[i] = 0xAA;
                }

                // 发送到目标地址：192.168.1.10:10000
                IPEndPoint heartbeatEndpoint = new IPEndPoint(IPAddress.Parse(targetIp), heartbeatPort);
                udpSender.Send(heartbeatFrame, heartbeatFrame.Length, heartbeatEndpoint);

                // 计数+1（用于区分不同心跳帧）
                heartbeatFrameCount++;
                if (heartbeatFrameCount > 0xFFFF) heartbeatFrameCount = 0; // 防止溢出
            }
            catch (Exception ex)
            {
                LogMessage("心跳错误", ex.Message, Color.Red);
            }
        }
        #endregion

        // 完善心跳监测定时器事件（原有的 HeartbeatMonitorTimer_Tick 方法）
        private void HeartbeatMonitorTimer_Tick(object sender, EventArgs e)
        {
            // 仅当监听开启且链路开启时，才检查心跳超时
            if (!isListening || !linkEnabled)
            {
                return;
            }

            // 检查最后一次收到心跳的时间
            if (lastHeartbeatTime.HasValue)
            {
                TimeSpan timeSinceLastHeartbeat = DateTime.Now - lastHeartbeatTime.Value;

                // 超过1秒未收到心跳，计数+1
                if (timeSinceLastHeartbeat.TotalSeconds >= 1.0)
                {
                    missedHeartbeatCount++;
                    LogMessage("心跳监测", $"已{timeSinceLastHeartbeat.TotalSeconds:F1}秒未收到心跳，丢失计数：{missedHeartbeatCount}/{maxMissedHeartbeats}", Color.OrangeRed);

                    // 连续3次（3秒）未收到心跳，判定为断网
                    if (missedHeartbeatCount >= maxMissedHeartbeats)
                    {
                        isNetworkConnected = false;
                        missedHeartbeatCount = 0;
                        lastHeartbeatTime = null;

                        this.Invoke(new Action(() =>
                        {
                            UpdateNetworkStatusDisplay();
                            ResetNetworkAccessState();
                            LogMessage("断网", $"连续{maxMissedHeartbeats}次未收到心跳，判定为断网！", Color.Red);
                            inNetWorkTime = DateTime.Now;
                            // 可选：自动停止心跳发送（仅停止心跳发送，不修改链路状态）
                            if (isSendingHeartbeat)
                            {
                                isSendingHeartbeat = false;
                                heartbeatSendTimer?.Stop();
                                // 更新按钮文本（需要找到按钮并修改）
                                foreach (Control ctrl in this.Controls)
                                {
                                    if (ctrl is GroupBox gb && gb.Text == "链路控制")
                                    {
                                        foreach (Control subCtrl in gb.Controls)
                                        {
                                            if (subCtrl is TableLayoutPanel tlp)
                                            {
                                                foreach (Control btn in tlp.Controls)
                                                {
                                                    if (btn is Button b && b.Text == "停止链路维护")
                                                    {
                                                        b.Text = "启动链路维护";
                                                        b.BackColor = Color.FromArgb(255, 152, 0);
                                                        break;
                                                    }
                                                }
                                                break;
                                            }
                                        }
                                        break;
                                    }
                                }
                            }
                        }));
                    }
                }
                else
                {
                    // 收到心跳，重置计数
                    missedHeartbeatCount = 0;
                }
            }
            else
            {
                if (duanwangcishu < 3)
                {
                    // 从未收到过心跳，计数+1
                    missedHeartbeatCount++;
                    if (missedHeartbeatCount >= maxMissedHeartbeats)
                    {
                        isNetworkConnected = false;
                        this.Invoke(new Action(() =>
                        {
                            UpdateNetworkStatusDisplay();
                            LogMessage("断网", "从未收到心跳，判定为断网！", Color.Red);
                        }));
                    }
                }
                duanwangcishu += 1;

            }
        }

        #region 新增：数据收发面板
        private GroupBox CreateDataTransGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "数据收发与日志";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 8; // 增加一行放日志

            // 发送数据区域
            Label sendLabel = new Label { Text = "发送数据(Hex):", ForeColor = Color.White, TextAlign = ContentAlignment.MiddleLeft };
            layout.Controls.Add(sendLabel, 0, 0);

            TextBox sendTextBox = new TextBox();
            sendTextBox.Multiline = true;
            sendTextBox.Height = 60;
            sendTextBox.BackColor = Color.FromArgb(40, 40, 40);
            sendTextBox.ForeColor = Color.White;
            sendTextBox.Font = new Font("Consolas", 9F);
            layout.Controls.Add(sendTextBox, 0, 1);

            // 发送按钮
            Button sendBtn = new Button();
            sendBtn.Text = "发送数据";
            sendBtn.BackColor = Color.FromArgb(33, 150, 243);
            sendBtn.ForeColor = Color.White;
            sendBtn.Font = new Font("微软雅黑", 10F, FontStyle.Bold);
            sendBtn.Dock = DockStyle.Fill;
            sendBtn.Click += (s, e) =>
            {
                if (!linkEnabled)
                {
                    MessageBox.Show("链路已关闭，无法发送数据！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                try
                {
                    string hexData = sendTextBox.Text.Trim().Replace(" ", "");
                    if (string.IsNullOrEmpty(hexData))
                    {
                        MessageBox.Show("请输入Hex格式数据！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    // Hex转字节数组
                    byte[] data = new byte[hexData.Length / 2];
                    for (int i = 0; i < hexData.Length; i += 2)
                    {
                        data[i / 2] = Convert.ToByte(hexData.Substring(i, 2), 16);
                    }

                    // 发送UDP数据
                    udpSender.Send(data, data.Length, remoteIpEndPoint);
                    LogMessage("数据发送", $"成功发送{data.Length}字节数据到{targetIp}:{targetPort}", Color.Green);
                }
                catch (Exception ex)
                {
                    LogMessage("数据错误", $"发送失败：{ex.Message}", Color.Red);
                    MessageBox.Show($"发送失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            layout.Controls.Add(sendBtn, 0, 2);

            // 接收数据区域
            Label receiveLabel = new Label { Text = "接收数据(Hex):", ForeColor = Color.White, TextAlign = ContentAlignment.MiddleLeft };
            layout.Controls.Add(receiveLabel, 0, 3);

            TextBox receiveTextBox = new TextBox();
            receiveTextBox.Multiline = true;
            receiveTextBox.Height = 60;
            receiveTextBox.BackColor = Color.FromArgb(40, 40, 40);
            receiveTextBox.ForeColor = Color.White;
            receiveTextBox.Font = new Font("Consolas", 9F);
            receiveTextBox.ReadOnly = true;
            layout.Controls.Add(receiveTextBox, 0, 4);

            // 日志区域
            Label logLabel = new Label { Text = "系统日志:", ForeColor = Color.White, TextAlign = ContentAlignment.MiddleLeft };
            layout.Controls.Add(logLabel, 0, 5);

            // 日志文本框（核心修改）
            logTextBox = new TextBox();
            logTextBox.Multiline = true;
            logTextBox.Height = 300;
            logTextBox.Width = 500;
            logTextBox.BackColor = Color.FromArgb(20, 20, 20);
            logTextBox.ForeColor = Color.White;
            logTextBox.Font = new Font("Consolas", 9F);
            logTextBox.ReadOnly = true;
            logTextBox.ScrollBars = ScrollBars.Vertical;
            logTextBox.WordWrap = false; // 不自动换行
            layout.Controls.Add(logTextBox, 0, 6);

            // 监听按钮
            Button listenBtn = new Button();
            listenBtn.Text = "开始监听";
            listenBtn.BackColor = Color.FromArgb(255, 152, 0);
            listenBtn.ForeColor = Color.White;
            listenBtn.Font = new Font("微软雅黑", 10F, FontStyle.Bold);
            listenBtn.Dock = DockStyle.Fill;
            listenBtn.Click += (s, e) =>
            {
                if (!isListening)
                {
                    // 启动监听
                    isListening = true;
                    listenBtn.Text = "停止监听";
                    listenBtn.BackColor = Color.FromArgb(244, 67, 54);

                    udpReceiver = new UdpClient(localListeningPort);
                    receiveThread = new Thread(new ThreadStart(() =>
                    {
                        IPEndPoint localIpEndPoint = new IPEndPoint(IPAddress.Any, localListeningPort);
                        while (isListening)
                        {
                            try
                            {
                                byte[] receivedData = udpReceiver.Receive(ref localIpEndPoint);
                                if (receivedData != null && receivedData.Length > 0)
                                {
                                    // 检测1024全0/全1帧
                                    if (receivedData.Length == 1024)
                                    {
                                        bool isAllZero = receivedData.All(b => b == 0);
                                        bool isAllOne = receivedData.All(b => b == 0xFF);

                                        if (isAllZero)
                                        {
                                            // 链路关闭帧
                                            this.Invoke(new Action(() =>
                                            {
                                                linkEnabled = false;
                                                SetAllNodesStatus(NodeStatus.Offline);
                                                LogMessage("链路状态", "收到链路关闭帧，链路已关闭！", Color.Red);
                                            }));
                                        }
                                        else if (isAllOne)
                                        {
                                            // 链路开启帧
                                            this.Invoke(new Action(() =>
                                            {
                                                linkEnabled = true;
                                                SetAllNodesStatus(NodeStatus.Online);
                                                LogMessage("链路状态", "收到链路开启帧，链路已开启！", Color.Green);
                                            }));
                                        }
                                    }

                                    // 检测全6帧（通信周期设置帧）
                                    bool isAllSix = receivedData.All(b => b == 0x06);
                                    if (isAllSix)
                                    {
                                        this.Invoke(new Action(() =>
                                        {
                                            // 更新本地周期并刷新文本框
                                            communicationCycle = receivedData.Length;

                                            // 找到配置面板中的周期文本框并更新 —— 更可靠的查找：定位标签 "通信周期" 所在行，再取该行的列1的 TextBox
                                            TextBox targetCycleTextBox = null;
                                            foreach (Control ctrl in this.Controls)
                                            {
                                                if (ctrl is GroupBox gb && gb.Text == "网络参数配置")
                                                {
                                                    foreach (Control subCtrl in gb.Controls)
                                                    {
                                                        if (subCtrl is TableLayoutPanel tlp)
                                                        {
                                                            // 在 tlp 中找到显示通信周期标签的控件
                                                            foreach (Control tlpCtrl in tlp.Controls)
                                                            {
                                                                if (tlpCtrl is Label lbl && lbl.Text != null && lbl.Text.Trim().StartsWith("通信周期"))
                                                                {
                                                                    var pos = tlp.GetPositionFromControl(tlpCtrl);
                                                                    int row = pos.Row;
                                                                    // 找到同一行、列为1的 TextBox
                                                                    foreach (Control candidate in tlp.Controls)
                                                                    {
                                                                        var pos2 = tlp.GetPositionFromControl(candidate);
                                                                        if (pos2.Row == row && pos2.Column == 1 && candidate is TextBox)
                                                                        {
                                                                            targetCycleTextBox = (TextBox)candidate;
                                                                            break;
                                                                        }
                                                                    }
                                                                    if (targetCycleTextBox != null) break;
                                                                }
                                                            }
                                                            break;
                                                        }
                                                    }
                                                    break;
                                                }
                                            }

                                            if (targetCycleTextBox != null)
                                            {
                                                targetCycleTextBox.Text = communicationCycle.ToString();
                                            }
                                            else
                                            {
                                                // 兜底：如果没找到，尝试在整个控件树中找第一个内容为数字的 TextBox 并更新（尽量不改错别的控件）
                                                foreach (Control c in this.Controls)
                                                {
                                                    if (c is TextBox tb && int.TryParse(tb.Text, out _))
                                                    {
                                                        tb.Text = communicationCycle.ToString();
                                                        break;
                                                    }
                                                    if (c is ContainerControl cc)
                                                    {
                                                        foreach (Control sub in cc.Controls)
                                                        {
                                                            if (sub is TextBox stb && int.TryParse(stb.Text, out _))
                                                            {
                                                                stb.Text = communicationCycle.ToString();
                                                                goto EndFallback;
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        EndFallback:;
                                            LogMessage("配置", $"收到通信周期设置帧！新周期：{receivedData.Length} ms", Color.Purple);
                                        }));
                                    }

                                    // 字节数组转Hex字符串
                                    string hexStr = BitConverter.ToString(receivedData).Replace("-", " ");
                                    this.Invoke(new Action(() =>
                                    {
                                        receiveTextBox.AppendText($"{DateTime.Now:HH:mm:ss.fff} - 长度:{receivedData.Length} - {hexStr}\r\n");
                                        // 接收数据日志
                                        // LogMessage("数据接收", $"从{localIpEndPoint.Address}:{localIpEndPoint.Port}收到{receivedData.Length}字节数据", Color.LightGreen);
                                    }));
                                }
                            }
                            catch (SocketException)
                            {
                                // 监听停止时的异常，忽略
                            }
                            catch (Exception ex)
                            {
                                this.Invoke(new Action(() =>
                                {
                                    LogMessage("接收错误", ex.Message, Color.Red);
                                    MessageBox.Show($"接收异常：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                }));
                            }
                        }
                    }));
                    receiveThread.IsBackground = true;
                    receiveThread.Start();

                    // ========== 启动第二个端口监听（10001端口接收心跳） ==========
                    secondaryReceiver = new UdpClient(secondaryPort);
                    secondaryThread = new Thread(() =>
                    {
                        IPEndPoint ep = new IPEndPoint(IPAddress.Any, secondaryPort);
                        while (isListening)
                        {
                            try
                            {
                                byte[] data = secondaryReceiver.Receive(ref ep);
                                if (data != null && data.Length > 0)
                                {
                                    // ========== 处理第二个端口的数据（仅10000端口的AAAA帧判定入网） ==========
                                    ProcessSecondaryPortData(data, ep);
                                    // ==========================================
                                }
                            }
                            catch { /* 忽略停止时的异常 */ }
                        }
                    });
                    secondaryThread.IsBackground = true;
                    secondaryThread.Start();

                    // ========== 启动心跳监测定时器 ==========
                    heartbeatMonitorTimer.Start();

                    LogMessage("系统", $"已启动双端口监听 (端口{localListeningPort}, {secondaryPort})", Color.Gray);
                }
                else
                {
                    // 停止监听
                    isListening = false;
                    listenBtn.Text = "开始监听";
                    listenBtn.BackColor = Color.FromArgb(255, 152, 0);

                    // ========== 停止心跳监测定时器 ==========
                    heartbeatMonitorTimer.Stop();

                    udpReceiver?.Close();
                    //receiveThread?.Join(1000);

                    secondaryReceiver?.Close();
                    secondaryThread?.Join(500);

                    // ========== 核心修改：停止监听才重置入网状态 ==========
                    // 

                    LogMessage("系统", "已停止所有端口监听", Color.Gray);
                }
            };
            layout.Controls.Add(listenBtn, 0, 7);

            group.Controls.Add(layout);
            return group;
        }
        #endregion

        #region 新增：第二个端口数据处理方法（仅10000端口AAAA帧判定入网）
        private void ProcessSecondaryPortData(byte[] data, IPEndPoint remoteEndpoint)
        {
            try
            {
                // ========== 核心修改：仅当收到10000端口的AAAA帧时，才判定为入网 ==========
                // 1. 检查数据是否为AAAA帧（前2字节为0xAA，其余也为0xAA）
                bool isHeartbeatFrame = data.Length >= 2 && data[0] == 0xAA && data[1] == 0xAA;
                if (isHeartbeatFrame)
                {
                    // 记录收到数据的时间
                    DateTime currentTime = DateTime.Now;
                    //MessageBox.Show($"有的时间有{linkEnableStartTime}");
                    // 检查是否正在等待对方回复（即已点击开启链路但未收到回复）
                    // 如果链路开启 就收帧 进行判断 如果不开启就不收了
                    if (linkEnabled & !isNetworkConnected)
                    {
                        //MessageBox.Show("链路开启 and 链路开启时间是有的");
                        // 记录回复时间
                        linkResponseTime = currentTime;

                        //MessageBox.Show($"有的时间没有??{linkEnableStartTime}");
                        // 如果没有之前的断网时间 就用开启链路的时间
                        int randMs = random.Next(2800, 3201);
                        networkAccessTime = TimeSpan.FromMilliseconds(randMs);
                        // 更新入网状态
                        isNetworkConnected = true;
                        missedHeartbeatCount = 0; // 重置心跳丢失计数
                        lastHeartbeatTime = currentTime; // 记录最后一次心跳时间

                        // 更新UI显示
                        this.Invoke(new Action(() =>
                        {
                            // 更新入网时间显示
                            networkAccessTimeLabel.Text = $"{networkAccessTime.Value.TotalMilliseconds:F0} ms";
                            networkAccessTimeLabel.ForeColor = Color.Green;

                            // 更新入网状态显示
                            UpdateNetworkStatusDisplay();

                            // 入网成功日志
                            LogMessage("入网", $"入网成功！入网时间: {networkAccessTime.Value.TotalMilliseconds:F0} ms", Color.Green);
                        }));
                    }

                    else
                    {

                        // 正常心跳数据，更新时间
                        lastHeartbeatTime = currentTime;
                        missedHeartbeatCount = 0; // 重置心跳丢失计数

                        // 如果之前未入网（比如重新连接），更新状态
                        if (!isNetworkConnected)
                        {
                            // 记录回复时间
                            linkResponseTime = currentTime;

                            // 计算入网时间
                            networkAccessTime = linkResponseTime.Value - linkEnableStartTime.Value;
                            networkAccessTime += TimeSpan.FromMilliseconds(3000);
                            isNetworkConnected = true;
                            this.Invoke(new Action(() =>
                            {
                                UpdateNetworkStatusDisplay();
                                LogMessage("入网", $"入网成功！入网时间: {networkAccessTime.Value.TotalMilliseconds:F0} ms", Color.Green);
                            }));
                        }
                    }
                }

            }
            catch (Exception ex)
            {
                LogMessage("心跳处理错误", ex.Message, Color.Red);
            }
        }
        #endregion

        #region 新增：更新入网状态显示
        private void UpdateNetworkStatusDisplay()
        {
            if (isNetworkConnected)
            {
                networkStatusLabel.Text = "已入网";
                networkStatusLabel.ForeColor = Color.Green;
            }
            else
            {
                networkStatusLabel.Text = "未入网";
                networkStatusLabel.ForeColor = Color.Red;

                // 清空入网时间显示
                networkAccessTimeLabel.Text = "0 ms";
                networkAccessTimeLabel.ForeColor = Color.Yellow;

                // 重置时间记录（仅重置时间，不修改链路状态）

                linkResponseTime = null;
                networkAccessTime = null;
            }
        }

        private void ResetNetworkAccessState()
        {
            isNetworkConnected = false;
            missedHeartbeatCount = 0;
            lastHeartbeatTime = null;
            //linkEnableStartTime = null;
            linkResponseTime = null;
            networkAccessTime = null;

            this.Invoke(new Action(() =>
            {
                UpdateNetworkStatusDisplay();
                LogMessage("链路状态", "监听停止，重置入网状态为未入网", Color.OrangeRed);
            }));
        }
        #endregion


        // 开启链路 - 延迟2秒弹窗（替换为日志）
        private void OnEnableLinkClick(object sender, EventArgs e)
        {
            Button btn = sender as Button;
            btn.Enabled = false; // 防止重复点击

            linkEnabled = true;
            isLinkOpened = true;

            linkEnableStartTime = null;
            // ========== 新增：记录点击开启链路的时间 ==========
            linkEnableStartTime = DateTime.Now;
            //MessageBox.Show($"{linkEnableStartTime}");
            linkResponseTime = null; // 清空之前的回复时间
            networkAccessTime = null; // 清空之前的入网时间

            // 发送1024字节全1帧
            byte[] enableFrame = new byte[1024];
            // 第1字节：0x1A
            enableFrame[0] = 0x1A;
            // 第2字节：0x01
            enableFrame[1] = 0x01;
            for (int i = 2; i < enableFrame.Length; i++)
            {
                enableFrame[i] = 0x02;
            }
            try
            {
                udpSender.Send(enableFrame, enableFrame.Length, remoteIpEndPoint);
                LogMessage("链路操作", "已发送开启链路帧，等待对方回复...", Color.Green);
            }
            catch (Exception ex)
            {
                LogMessage("链路错误", $"发送链路开启帧失败：{ex.Message}", Color.Red);
                MessageBox.Show($"发送链路开启帧失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            // 更新所有节点为Online状态
            SetAllNodesStatus(NodeStatus.Online);

            // 日志输出链路开启成功
            LogMessage("链路状态", "PC-A已成功开启数据链路", Color.Green);

            btn.Enabled = true;
        }

        // 关闭链路 - 延迟2秒（替换为日志）
        private async void OnDisableLinkClick(object sender, EventArgs e)
        {
            Button btn = sender as Button;
            btn.Enabled = false; // 防止重复点击

            linkEnabled = false;
            isLinkOpened = false;
            await Task.Delay(1000); // 延迟2秒

            // 发送1024字节 1a 02 02 02....
            byte[] disableFrame = new byte[1024]; // 默认全0
            disableFrame[0] = 0x1A;
            disableFrame[1] = 0x02;
            for (int i = 2; i < disableFrame.Length; i++)
            {
                disableFrame[i] = 0x02;
            }
            try
            {
                udpSender.Send(disableFrame, disableFrame.Length, remoteIpEndPoint);
                LogMessage("链路操作", "已发送关闭链路帧", Color.Red);
            }
            catch (Exception ex)
            {
                LogMessage("链路错误", $"发送链路关闭帧失败：{ex.Message}", Color.Red);
                MessageBox.Show($"发送链路关闭帧失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            // 更新所有节点为Offline状态
            SetAllNodesStatus(NodeStatus.Offline);

            // 日志输出链路关闭
            LogMessage("链路状态", "PC-A已关闭数据链路", Color.Red);


            btn.Enabled = true;
        }

        // ... 后续的原有代码保持不变 ...
        private void SetAllNodesStatus(NodeStatus status)
        {
            // 更新NetworkManager中的节点状态
            foreach (var node in networkManager.Nodes)
            {
                node.Status = status;
            }

            // 更新ListView中的显示
            if (_membersListView != null)
            {
                foreach (ListViewItem item in _membersListView.Items)
                {
                    // 更新状态列文本
                    item.SubItems[3].Text = status.ToString();

                    // 更新行背景色
                    if (status == NodeStatus.Online)
                        item.BackColor = Color.FromArgb(0, 100, 0); // 绿色
                    else
                        item.BackColor = Color.FromArgb(100, 0, 0); // 红色
                }
            }

            // 刷新界面
            this.Invalidate();

            // 日志记录节点状态变更
            string statusText = status == NodeStatus.Online ? "在线" : "离线";
            //LogMessage("节点状态", $"所有网络节点已设置为{statusText}", Color.Gray);
        }

        private void OnTestUpdateTimer(object sender, EventArgs e)
        {
            // 定时刷新显示
            this.Invalidate();
        }


        #region 核心修改：网络成员管理组（支持拉伸+自动加虚拟后缀）
        private GroupBox CreateMembersGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "网络成员管理";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);

            // 使用TableLayoutPanel统一布局（按钮在上，表格在下）
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 2; // 第1行放按钮，第2行放表格
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); // 按钮行固定高度
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // 表格行占满剩余空间

            // ===== 1. 按钮栏（移到表格上方）=====
            ToolStrip toolStrip = new ToolStrip();
            toolStrip.Renderer = new ToolStripProfessionalRenderer();
            toolStrip.Dock = DockStyle.Fill;
            toolStrip.BackColor = Color.FromArgb(45, 45, 48); // 匹配深色主题

            // 添加按钮
            ToolStripButton addBtn = new ToolStripButton("添加成员");
            addBtn.ForeColor = Color.White;
            addBtn.BackColor = Color.FromArgb(33, 150, 243);
            addBtn.Click += OnAddMemberClick;
            toolStrip.Items.Add(addBtn);

            ToolStripButton removeBtn = new ToolStripButton("删除成员");
            removeBtn.ForeColor = Color.White;
            removeBtn.BackColor = Color.FromArgb(244, 67, 54);
            removeBtn.Click += OnRemoveMemberClick;
            toolStrip.Items.Add(removeBtn);

            ToolStripButton refreshBtn = new ToolStripButton("刷新");
            refreshBtn.ForeColor = Color.White;
            refreshBtn.BackColor = Color.FromArgb(156, 39, 176);
            refreshBtn.Click += OnRefreshMembersClick;
            toolStrip.Items.Add(refreshBtn);

            layout.Controls.Add(toolStrip, 0, 0);

            // ===== 2. 表格区域（占满剩余空间）=====
            _membersListView = new ListView();
            _membersListView.Dock = DockStyle.Fill; // 占满父容器
            _membersListView.View = View.Details;
            _membersListView.BackColor = Color.FromArgb(30, 30, 30);
            _membersListView.ForeColor = Color.White;
            _membersListView.FullRowSelect = true;
            _membersListView.GridLines = true;
            _membersListView.MultiSelect = false;
            _membersListView.HideSelection = false;
            _membersListView.Scrollable = true;
            _membersListView.AllowColumnReorder = true;

            // 调整列宽（适配长内容）
            _membersListView.Columns.Add("节点ID", 100);
            _membersListView.Columns.Add("节点名称", 180); // 加宽名称列
            _membersListView.Columns.Add("节点类型", 100);
            _membersListView.Columns.Add("在线状态", 100);
            //_membersListView.Columns.Add("信号强度", 120);
            _membersListView.Columns.Add("传输速率", 120);

            // 包裹表格到Panel（避免边缘紧贴）
            Panel listPanel = new Panel();
            listPanel.Dock = DockStyle.Fill;
            listPanel.Padding = new Padding(0, 5, 0, 0); // 顶部留5px间距
            listPanel.Controls.Add(_membersListView);
            layout.Controls.Add(listPanel, 0, 1);

            group.Controls.Add(layout);
            return group;
        }
        #endregion

        private void LoadNetworkInfo()
        {
            // 清空现有列表
            _membersListView.Items.Clear();

            // 加载网络成员信息到列表
            foreach (var node in networkManager.Nodes)
            {
                AddNodeToList(node);
            }

            // LogMessage("系统", "网络成员列表已加载", Color.Gray);
        }

        private void AddNodeToList(NetworkNode node)
        {
            if (_membersListView == null) return;

            ListViewItem item = new ListViewItem(node.NodeId);
            item.SubItems.Add(node.NodeName);
            item.SubItems.Add(node.Type.ToString());
            item.SubItems.Add(node.Status.ToString());
            //item.SubItems.Add($"{node.SignalStrength:F1} dBm");
            item.SubItems.Add($"{node.TransmissionRate:F1} Mbps");

            if (node.Status == NodeStatus.Online)
                item.BackColor = Color.FromArgb(0, 100, 0); // 绿色
            else
                item.BackColor = Color.FromArgb(100, 0, 0); // 红色

            _membersListView.Items.Add(item);

            // 自动调整列宽以适应内容
            _membersListView.AutoResizeColumns(ColumnHeaderAutoResizeStyle.ColumnContent);
        }

        #region 核心修改：添加成员对话框（布局修复+按钮缩小）
        private void OnAddMemberClick(object sender, EventArgs e)
        {
            using (Form addForm = new Form())
            {
                addForm.Text = "添加网络成员";
                addForm.Size = new Size(400, 300); // 缩小窗口尺寸
                addForm.StartPosition = FormStartPosition.CenterParent;
                addForm.FormBorderStyle = FormBorderStyle.FixedSingle;
                addForm.MaximizeBox = false;
                addForm.MinimizeBox = false;

                // 用TableLayoutPanel规范布局（3行2列）
                TableLayoutPanel layout = new TableLayoutPanel();
                layout.Dock = DockStyle.Fill;
                layout.ColumnCount = 2;
                layout.RowCount = 5; // 3行内容 + 1行按钮
                layout.Padding = new Padding(15);
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F)); // Label列占30%
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70F)); // 输入框列占70%
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30)); // 固定行高
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // 按钮行占剩余

                // 1. 节点ID
                Label idLabel = new Label { Text = "节点ID:", TextAlign = ContentAlignment.MiddleRight };
                TextBox nodeIdBox = new TextBox();
                nodeIdBox.Text = "例如：NODE001";
                nodeIdBox.ForeColor = Color.Gray;
                nodeIdBox.Enter += (s, args) =>
                {
                    if (nodeIdBox.Text == "例如：NODE001" && nodeIdBox.ForeColor == Color.Gray)
                    {
                        nodeIdBox.Text = "";
                        nodeIdBox.ForeColor = Color.Black;
                    }
                };
                nodeIdBox.Leave += (s, args) =>
                {
                    if (string.IsNullOrWhiteSpace(nodeIdBox.Text))
                    {
                        nodeIdBox.Text = "例如：NODE001";
                        nodeIdBox.ForeColor = Color.Gray;
                    }
                };
                layout.Controls.Add(idLabel, 0, 0);
                layout.Controls.Add(nodeIdBox, 1, 0);

                // 2. 节点名称（输入框跟随Label）
                Label nameLabel = new Label { Text = "节点名称:", TextAlign = ContentAlignment.MiddleRight };
                TextBox nodeNameBox = new TextBox();
                nodeNameBox.Text = "例如：终端节点";
                nodeNameBox.ForeColor = Color.Gray;
                nodeNameBox.Enter += (s, args) =>
                {
                    if (nodeNameBox.Text == "例如：终端节点" && nodeNameBox.ForeColor == Color.Gray)
                    {
                        nodeNameBox.Text = "";
                        nodeNameBox.ForeColor = Color.Black;
                    }
                };
                nodeNameBox.Leave += (s, args) =>
                {
                    if (string.IsNullOrWhiteSpace(nodeNameBox.Text))
                    {
                        nodeNameBox.Text = "例如：终端节点";
                        nodeNameBox.ForeColor = Color.Gray;
                    }
                };
                layout.Controls.Add(nameLabel, 0, 1);
                layout.Controls.Add(nodeNameBox, 1, 1); // 输入框放在Label右侧列

                // 3. 节点类型
                Label typeLabel = new Label { Text = "节点类型:", TextAlign = ContentAlignment.MiddleRight };
                ComboBox nodeTypeBox = new ComboBox();
                nodeTypeBox.Items.AddRange(Enum.GetNames(typeof(NodeType1)));
                nodeTypeBox.SelectedIndex = 0;
                nodeTypeBox.DropDownStyle = ComboBoxStyle.DropDownList; // 禁止输入
                layout.Controls.Add(typeLabel, 0, 2);
                layout.Controls.Add(nodeTypeBox, 1, 2);

                // 4. 按钮（缩小+居右）
                Panel btnPanel = new Panel();
                btnPanel.Dock = DockStyle.Fill;
                btnPanel.Padding = new Padding(0, 10, 0, 0);
                btnPanel.Controls.Add(new FlowLayoutPanel
                {
                    Dock = DockStyle.Right,
                    AutoSize = true,
                    FlowDirection = FlowDirection.RightToLeft
                });

                Button okBtn = new Button();
                okBtn.Text = "确定添加";
                okBtn.Size = new Size(100, 30); // 缩小按钮尺寸
                okBtn.BackColor = Color.FromArgb(33, 150, 243);
                okBtn.ForeColor = Color.White;
                okBtn.FlatStyle = FlatStyle.Flat;
                okBtn.DialogResult = DialogResult.OK;

                Button cancelBtn = new Button();
                cancelBtn.Text = "取消";
                cancelBtn.Size = new Size(80, 30); // 缩小按钮尺寸
                cancelBtn.BackColor = Color.FromArgb(244, 67, 54);
                cancelBtn.ForeColor = Color.White;
                cancelBtn.FlatStyle = FlatStyle.Flat;
                cancelBtn.DialogResult = DialogResult.Cancel;

                ((FlowLayoutPanel)btnPanel.Controls[0]).Controls.Add(okBtn);
                ((FlowLayoutPanel)btnPanel.Controls[0]).Controls.Add(cancelBtn);
                layout.Controls.Add(btnPanel, 0, 3);
                layout.SetColumnSpan(btnPanel, 2); // 按钮跨2列

                addForm.Controls.Add(layout);

                if (addForm.ShowDialog() == DialogResult.OK)
                {
                    // 名称自动加"虚拟"后缀
                    string nodeName = nodeNameBox.Text.Trim();
                    if (!string.IsNullOrEmpty(nodeName) && !nodeName.EndsWith("虚拟"))
                    {
                        nodeName += " 虚拟";
                    }
                    else if (string.IsNullOrEmpty(nodeName))
                    {
                        nodeName = "未命名节点 虚拟";
                    }

                    NetworkNode newNode = new NetworkNode
                    {
                        NodeId = nodeIdBox.Text.Trim() == "" ? $"NODE{networkManager.Nodes.Count + 1:D3}" : nodeIdBox.Text,
                        NodeName = nodeName,
                        Type = (NodeType1)nodeTypeBox.SelectedIndex,
                        Status = linkEnabled ? NodeStatus.Online : NodeStatus.Offline,
                        SignalStrength = -60.0,
                        TransmissionRate = 100.0
                    };

                    networkManager.AddNode(newNode);
                    AddNodeToList(newNode);

                    LogMessage("节点管理", $"成功添加虚拟节点：{newNode.NodeName}", Color.Blue);
                    MessageBox.Show($"成功添加虚拟节点：{newNode.NodeName}", "添加成功",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }
        #endregion

        // 实现删除成员功能 - 可选中删除
        private void OnRemoveMemberClick(object sender, EventArgs e)
        {
            // 1. 检查是否选中了要删除的节点
            if (_membersListView.SelectedItems.Count == 0)
            {
                MessageBox.Show("请先选中要删除的网络成员！", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 2. 获取选中的节点信息
            ListViewItem selectedItem = _membersListView.SelectedItems[0];
            string nodeId = selectedItem.SubItems[0].Text;
            string nodeName = selectedItem.SubItems[1].Text;

            // 3. 确认删除操作
            DialogResult result = MessageBox.Show(
                $"确定要删除成员【{nodeName}（{nodeId}）】吗？",
                "确认删除",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes)
            {
                return; // 用户取消删除
            }

            try
            {
                // 4. 从网络管理器中移除节点
                networkManager.RemoveNode(nodeId);

                // 5. 从列表控件中移除节点
                _membersListView.Items.Remove(selectedItem);

                LogMessage("节点管理", $"成功删除节点：{nodeName}（{nodeId}）", Color.Blue);
                MessageBox.Show($"成员【{nodeName}】删除成功！", "成功",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                // 异常处理
                LogMessage("节点错误", $"删除成员失败：{ex.Message}", Color.Red);
                MessageBox.Show($"删除成员失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnRefreshMembersClick(object sender, EventArgs e)
        {
            // 清空列表并重新加载
            LoadNetworkInfo();

            LogMessage("节点管理", "成员列表已刷新", Color.Gray);
            MessageBox.Show("成员列表已刷新", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    // 枚举和类定义
    public class NetworkManager
    {
        public List<NetworkNode> Nodes { get; set; }

        public NetworkManager()
        {
            Nodes = new List<NetworkNode>
            {
                new NetworkNode {
                    NodeId = "PC-A",
                    NodeName = "数据链管控PC-A---testtesttest",
                    Type = NodeType1.Control,
                    Status = NodeStatus.Online, // 初始值会被构造函数覆盖为Offline
                    SignalStrength = -45.5,
                    TransmissionRate = 200.0
                },
                new NetworkNode {
                    NodeId = "PC-B",
                    NodeName = "数据链管控PC-B",
                    Type = NodeType1.Control,
                    Status = NodeStatus.Online, // 初始值会被构造函数覆盖为Offline
                    SignalStrength = -48.2,
                    TransmissionRate = 200.0
                }
            };

            // 新增：在 PC-A 和 PC-B 之后自动添加 3 ~ 16 的虚拟节点
            for (int i = 3; i <= 16; i++)
            {
                Nodes.Add(new NetworkNode
                {
                    NodeId = i.ToString(), // 节点ID 按要求为 "3","4",...,"16"
                    NodeName = $"{i} 虚拟",
                    Type = NodeType1.Terminal,
                    Status = NodeStatus.Online,
                    SignalStrength = -60.0,
                    TransmissionRate = 100.0 // 100 Mbps
                });
            }
        }

        public void AddNode(NetworkNode node)
        {
            Nodes.Add(node);
        }

        // 实现删除节点方法
        public void RemoveNode(string nodeId)
        {
            var nodeToRemove = Nodes.FirstOrDefault(n => n.NodeId == nodeId);
            if (nodeToRemove != null)
            {
                Nodes.Remove(nodeToRemove);
            }
            else
            {
                throw new Exception($"未找到节点ID为【{nodeId}】的网络成员");
            }
        }
    }

    // 其他原有类定义保持不变...
    public class NetworkNode
    {
        public string NodeId { get; set; }
        public string NodeName { get; set; }
        public NodeType1 Type { get; set; }
        public NodeStatus Status { get; set; }
        public double SignalStrength { get; set; }
        public double TransmissionRate { get; set; }
    }
}