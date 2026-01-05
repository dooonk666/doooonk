using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using BroadbandDataLinkHMI.Managers;
using BroadbandDataLinkHMI.Controls;
using NetworkManager = BroadbandDataLinkHMI.Controls.ucNetwork;

namespace BroadbandDataLinkHMI
{
    public partial class MainForm : Form
    {
        private CommunicationManager commManager;
        private NetworkManager networkManager;
        private MonitoringManager monitoringManager;
        
        private ucTopology topologyControl;
        private ucCommunication communicationControl;
        private ucQoS qosControl;
        private ucNetwork networkControl;
        private ucMonitoring monitoringControl;
        private ucAdvanced advancedControl;

        public MainForm()
        {
            InitializeComponent();
            InitializeManagers();
            InitializeControls();
            SetupLayout();
        }

        private void InitializeManagers()
        {
            commManager = new CommunicationManager();
            networkManager = new NetworkManager();
            monitoringManager = new MonitoringManager();
            
            // 设置事件处理
            //commManager.DataReceived += OnDataReceived;
            //networkManager.NodeStatusChanged += OnNodeStatusChanged;
            //monitoringManager.MonitoringDataUpdated += OnMonitoringDataUpdated;
        }

        private void InitializeControls()
        {
            // 创建各个功能控件
            topologyControl = new ucTopology();
            communicationControl = new ucCommunication();
            qosControl = new ucQoS();
            networkControl = new ucNetwork();
            monitoringControl = new ucMonitoring();
            advancedControl = new ucAdvanced();
            
            // 设置控件属性
            topologyControl.Dock = DockStyle.Fill;
            communicationControl.Dock = DockStyle.Fill;
            qosControl.Dock = DockStyle.Fill;
            networkControl.Dock = DockStyle.Fill;
            monitoringControl.Dock = DockStyle.Fill;
            advancedControl.Dock = DockStyle.Fill;
        }

        private void SetupLayout()
        {
            // 主窗体设置
            this.Text = "宽带XX数据链上位机控制系统";
            this.Size = new Size(1400, 900);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.WindowState = FormWindowState.Maximized;

            // 创建菜单栏
            //CreateMenuStrip();
            
            // 创建状态栏
            CreateStatusStrip();
            
            // 创建主布局
            CreateMainLayout();
        }

        private void CreateMenuStrip()
        {
            MenuStrip menuStrip = new MenuStrip();
            
            // 文件菜单
            ToolStripMenuItem fileMenu = new ToolStripMenuItem("文件(&F)");
            fileMenu.DropDownItems.Add("新建配置", null, OnNewConfig);
            fileMenu.DropDownItems.Add("打开配置", null, OnOpenConfig);
            fileMenu.DropDownItems.Add("保存配置", null, OnSaveConfig);
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add("退出", null, OnExit);
            
            // 视图菜单
            ToolStripMenuItem viewMenu = new ToolStripMenuItem("视图(&V)");
            viewMenu.DropDownItems.Add("网络拓扑", null, (s, e) => ShowControl(topologyControl));
            viewMenu.DropDownItems.Add("通信控制", null, (s, e) => ShowControl(communicationControl));
            viewMenu.DropDownItems.Add("QoS管理", null, (s, e) => ShowControl(qosControl));
            viewMenu.DropDownItems.Add("网络管理", null, (s, e) => ShowControl(networkControl));
            viewMenu.DropDownItems.Add("监控监视", null, (s, e) => ShowControl(monitoringControl));
            viewMenu.DropDownItems.Add("高级功能", null, (s, e) => ShowControl(advancedControl));
            
            // 工具菜单
            ToolStripMenuItem toolsMenu = new ToolStripMenuItem("工具(&T)");
            toolsMenu.DropDownItems.Add("系统设置", null, OnSystemSettings);
            toolsMenu.DropDownItems.Add("数据导出", null, OnDataExport);
            toolsMenu.DropDownItems.Add("日志查看", null, OnLogView);
            
            // 帮助菜单
            ToolStripMenuItem helpMenu = new ToolStripMenuItem("帮助(&H)");
            helpMenu.DropDownItems.Add("用户手册", null, OnUserManual);
            helpMenu.DropDownItems.Add("关于系统", null, OnAbout);
            
            menuStrip.Items.AddRange(new ToolStripItem[] {
                fileMenu, viewMenu, toolsMenu, helpMenu
            });
            
            this.MainMenuStrip = menuStrip;
            this.Controls.Add(menuStrip);
        }

        private void CreateStatusStrip()
        {
            StatusStrip statusStrip = new StatusStrip();
            
            ToolStripStatusLabel statusLabel = new ToolStripStatusLabel("就绪");
            ToolStripStatusLabel timeLabel = new ToolStripStatusLabel(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            ToolStripStatusLabel connectionLabel = new ToolStripStatusLabel("连接状态: 未连接");
            
            statusStrip.Items.AddRange(new ToolStripItem[] {
                statusLabel, new ToolStripSeparator(), 
                connectionLabel, new ToolStripSeparator(),
                timeLabel
            });
            
            // 定时更新时间
            Timer timer = new Timer();
            timer.Interval = 1000;
            timer.Tick += (s, e) => {
                timeLabel.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            };
            timer.Start();
            
            this.Controls.Add(statusStrip);
        }

        private void CreateMainLayout()
        {
            // 创建主容器
            Panel mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.Padding = new Padding(5);
            
            // 创建左侧导航面板
            Panel navPanel = new Panel();
            navPanel.Width = 200;
            navPanel.Dock = DockStyle.Left;
            navPanel.BackColor = Color.FromArgb(45, 45, 48);
            
            // 创建导航按钮
            CreateNavigationButtons(navPanel);
            
            // 创建主内容区域
            Panel contentPanel = new Panel();
            contentPanel.Dock = DockStyle.Fill;
            contentPanel.BackColor = Color.FromArgb(30, 30, 30);
            
            // 默认显示拓扑控制
            contentPanel.Controls.Add(topologyControl);
            
            // 创建分割容器
            SplitContainer splitContainer = new SplitContainer();
            splitContainer.Dock = DockStyle.Fill;
            splitContainer.SplitterDistance = 200;
            splitContainer.FixedPanel = FixedPanel.Panel1;
            splitContainer.Panel1.Controls.Add(navPanel);
            splitContainer.Panel2.Controls.Add(contentPanel);
            
            mainPanel.Controls.Add(splitContainer);
            this.Controls.Add(mainPanel);
        }

        private void CreateNavigationButtons(Panel navPanel)
        {
            string[] buttonTexts = {
                "网络拓扑", "通信控制", "QoS管理", 
                "网络管理", "监控监视", "高级功能"
            };
            
            UserControl[] controls = {
                topologyControl, communicationControl, qosControl,
                networkControl, monitoringControl, advancedControl
            };
            
            for (int i = 0; i < buttonTexts.Length; i++)
            {
                Button btn = new Button();
                btn.Text = buttonTexts[i];
                btn.Top = i * 50 + 20;
                btn.Left = 10;
                btn.Width = 180;
                btn.Height = 40;
                btn.FlatStyle = FlatStyle.Flat;
                btn.BackColor = Color.FromArgb(63, 63, 70);
                btn.ForeColor = Color.White;
                btn.Font = new Font("Microsoft YaHei", 10F);
                
                // 保存对应的控件引用
                UserControl targetControl = controls[i];
                btn.Click += (s, e) => ShowControl(targetControl);
                
                navPanel.Controls.Add(btn);
            }
        }

        private void ShowControl(UserControl control)
        {
            // 找到内容面板并切换控件
            foreach (Control ctrl in this.Controls)
            {
                if (ctrl is Panel panel && panel.Dock == DockStyle.Fill)
                {
                    SplitContainer splitContainer = panel.Controls[0] as SplitContainer;
                    if (splitContainer != null)
                    {
                        Panel contentPanel = splitContainer.Panel2.Controls[0] as Panel;
                        if (contentPanel != null)
                        {
                            contentPanel.Controls.Clear();
                            contentPanel.Controls.Add(control);
                        }
                    }
                    break;
                }
            }
        }

        // 事件处理方法
        private void OnDataReceived(object sender, DataReceivedEventArgs e)
        {
            // 处理接收到的数据
            this.Invoke(new Action(() => {
                // 更新界面显示
            }));
        }

        private void OnNodeStatusChanged(object sender, NodeStatusEventArgs e)
        {
            // 处理节点状态变化
            this.Invoke(new Action(() => {
                // 更新拓扑显示
            }));
        }

        private void OnMonitoringDataUpdated(object sender, MonitoringDataEventArgs e)
        {
            // 处理监控数据更新
            this.Invoke(new Action(() => {
                // 更新监控显示
            }));
        }

        // 菜单事件处理
        private void OnNewConfig(object sender, EventArgs e)
        {
            // 新建配置
        }

        private void OnOpenConfig(object sender, EventArgs e)
        {
            // 打开配置
        }

        private void OnSaveConfig(object sender, EventArgs e)
        {
            // 保存配置
        }

        private void OnExit(object sender, EventArgs e)
        {
            this.Close();
        }

        private void OnSystemSettings(object sender, EventArgs e)
        {
            // 系统设置
        }

        private void OnDataExport(object sender, EventArgs e)
        {
            // 数据导出
        }

        private void OnLogView(object sender, EventArgs e)
        {
            // 日志查看
        }

        private void OnUserManual(object sender, EventArgs e)
        {
            // 用户手册
        }

        private void OnAbout(object sender, EventArgs e)
        {
            MessageBox.Show("宽带XX数据链上位机控制系统 v1.0", "关于系统");
        }

        private void LoadDefaultSettings()
        {
            // 加载默认设置
        }
    }

    // 事件参数类
    public class DataReceivedEventArgs : EventArgs
    {
        public byte[] Data { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class NodeStatusEventArgs : EventArgs
    {
        public string NodeId { get; set; }
        public string Status { get; set; }
    }

    public class MonitoringDataEventArgs : EventArgs
    {
        public Dictionary<string, object> Data { get; set; }
    }
}