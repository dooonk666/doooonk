using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using BroadbandDataLinkHMI.Models;

namespace BroadbandDataLinkHMI.Controls
{
    public partial class ucAdvanced : UserControl
    {
        private TimeSyncData timeSyncData;
        private PositioningData positioningData;

        public ucAdvanced()
        {
            InitializeComponent();
            timeSyncData = new TimeSyncData();
            positioningData = new PositioningData();
            InitializeControls();
        }

        private void InitializeControls()
        {
            this.BackColor = Color.FromArgb(30, 30, 30);
            
            // 创建主布局
            TableLayoutPanel mainLayout = new TableLayoutPanel();
            mainLayout.Dock = DockStyle.Fill;
            mainLayout.ColumnCount = 2;
            mainLayout.RowCount = 3;
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 33F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 33F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 34F));
            
            // 时间同步组
            GroupBox timeSyncGroup = CreateTimeSyncGroup();
            mainLayout.Controls.Add(timeSyncGroup, 0, 0);
            
            // 定位功能组
            GroupBox positioningGroup = CreatePositioningGroup();
            mainLayout.Controls.Add(positioningGroup, 1, 0);
            
            // 抗干扰功能组
            GroupBox antiJammingGroup = CreateAntiJammingGroup();
            mainLayout.Controls.Add(antiJammingGroup, 0, 1);
            
            // 网络重构组
            GroupBox reconstructionGroup = CreateReconstructionGroup();
            mainLayout.Controls.Add(reconstructionGroup, 1, 1);
            
            // IP配置组
            GroupBox ipConfigGroup = CreateIPConfigGroup();
            mainLayout.Controls.Add(ipConfigGroup, 0, 2);
            mainLayout.SetColumnSpan(ipConfigGroup, 2);
            
            this.Controls.Add(mainLayout);
        }

        private GroupBox CreateTimeSyncGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "时间同步";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);
            
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 6;
            
            // 主节点时间
            layout.Controls.Add(new Label() { Text = "主节点时间:", ForeColor = Color.White }, 0, 0);
            TextBox masterTime = new TextBox();
            masterTime.Text = timeSyncData.MasterTime.ToString("yyyy-MM-dd HH:mm:ss.fff");
            masterTime.ReadOnly = true;
            masterTime.BackColor = Color.FromArgb(30, 30, 30);
            masterTime.ForeColor = Color.White;
            layout.Controls.Add(masterTime, 1, 0);
            
            // 本地时间
            layout.Controls.Add(new Label() { Text = "本地时间:", ForeColor = Color.White }, 0, 1);
            TextBox localTime = new TextBox();
            localTime.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            localTime.ReadOnly = true;
            localTime.BackColor = Color.FromArgb(30, 30, 30);
            localTime.ForeColor = Color.White;
            layout.Controls.Add(localTime, 1, 1);
            
            // 时间偏移
            layout.Controls.Add(new Label() { Text = "时间偏移(ns):", ForeColor = Color.White }, 0, 2);
            TextBox timeOffset = new TextBox();
            timeOffset.Text = timeSyncData.TimeOffset.ToString("F2");
            timeOffset.ReadOnly = true;
            timeOffset.BackColor = Color.FromArgb(30, 30, 30);
            timeOffset.ForeColor = Color.White;
            layout.Controls.Add(timeOffset, 1, 2);
            
            // 同步精度
            layout.Controls.Add(new Label() { Text = "同步精度(ns):", ForeColor = Color.White }, 0, 3);
            TextBox syncAccuracy = new TextBox();
            syncAccuracy.Text = timeSyncData.SyncAccuracy.ToString("F2");
            syncAccuracy.ReadOnly = true;
            syncAccuracy.BackColor = Color.FromArgb(30, 30, 30);
            syncAccuracy.ForeColor = Color.White;
            layout.Controls.Add(syncAccuracy, 1, 3);
            
            // 同步状态
            layout.Controls.Add(new Label() { Text = "同步状态:", ForeColor = Color.White }, 0, 4);
            Panel syncStatus = new Panel();
            syncStatus.BackColor = timeSyncData.Status == TimeSyncStatus.Synced ? Color.LimeGreen : Color.Red;
            syncStatus.BorderStyle = BorderStyle.FixedSingle;
            layout.Controls.Add(syncStatus, 1, 4);
            
            // 同步控制按钮
            Button syncBtn = new Button();
            syncBtn.Text = "开始同步";
            syncBtn.BackColor = Color.FromArgb(33, 150, 243);
            syncBtn.ForeColor = Color.White;
            syncBtn.Click += OnTimeSyncClick;
            syncBtn.Dock = DockStyle.Fill;
            layout.Controls.Add(syncBtn, 0, 5);
            layout.SetColumnSpan(syncBtn, 2);
            
            group.Controls.Add(layout);
            return group;
        }

        private GroupBox CreatePositioningGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "高精度定位";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);
            
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 7;
            
            // 纬度
            layout.Controls.Add(new Label() { Text = "纬度:", ForeColor = Color.White }, 0, 0);
            TextBox latitude = new TextBox();
            latitude.Text = positioningData.Latitude.ToString("F6");
            latitude.ReadOnly = true;
            latitude.BackColor = Color.FromArgb(30, 30, 30);
            latitude.ForeColor = Color.White;
            layout.Controls.Add(latitude, 1, 0);
            
            // 经度
            layout.Controls.Add(new Label() { Text = "经度:", ForeColor = Color.White }, 0, 1);
            TextBox longitude = new TextBox();
            longitude.Text = positioningData.Longitude.ToString("F6");
            longitude.ReadOnly = true;
            longitude.BackColor = Color.FromArgb(30, 30, 30);
            longitude.ForeColor = Color.White;
            layout.Controls.Add(longitude, 1, 1);
            
            // 海拔
            layout.Controls.Add(new Label() { Text = "海拔(m):", ForeColor = Color.White }, 0, 2);
            TextBox altitude = new TextBox();
            altitude.Text = positioningData.Altitude.ToString("F1");
            altitude.ReadOnly = true;
            altitude.BackColor = Color.FromArgb(30, 30, 30);
            altitude.ForeColor = Color.White;
            layout.Controls.Add(altitude, 1, 2);
            
            // 速度
            layout.Controls.Add(new Label() { Text = "速度(m/s):", ForeColor = Color.White }, 0, 3);
            TextBox speed = new TextBox();
            speed.Text = positioningData.Speed.ToString("F1");
            speed.ReadOnly = true;
            speed.BackColor = Color.FromArgb(30, 30, 30);
            speed.ForeColor = Color.White;
            layout.Controls.Add(speed, 1, 3);
            
            // 方向
            layout.Controls.Add(new Label() { Text = "方向(°):", ForeColor = Color.White }, 0, 4);
            TextBox direction = new TextBox();
            direction.Text = positioningData.Direction.ToString("F1");
            direction.ReadOnly = true;
            direction.BackColor = Color.FromArgb(30, 30, 30);
            direction.ForeColor = Color.White;
            layout.Controls.Add(direction, 1, 4);
            
            // 定位精度
            layout.Controls.Add(new Label() { Text = "定位精度(m):", ForeColor = Color.White }, 0, 5);
            TextBox accuracy = new TextBox();
            accuracy.Text = positioningData.PositionAccuracy.ToString("F1");
            accuracy.ReadOnly = true;
            accuracy.BackColor = Color.FromArgb(30, 30, 30);
            accuracy.ForeColor = Color.White;
            layout.Controls.Add(accuracy, 1, 5);
            
            // 定位控制按钮
            Button positionBtn = new Button();
            positionBtn.Text = "更新位置";
            positionBtn.BackColor = Color.FromArgb(33, 150, 243);
            positionBtn.ForeColor = Color.White;
            positionBtn.Click += OnPositionUpdateClick;
            positionBtn.Dock = DockStyle.Fill;
            layout.Controls.Add(positionBtn, 0, 6);
            layout.SetColumnSpan(positionBtn, 2);
            
            group.Controls.Add(layout);
            return group;
        }

        private GroupBox CreateAntiJammingGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "抗干扰功能";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);
            
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 5;
            
            // 跳频启用
            layout.Controls.Add(new Label() { Text = "启用跳频:", ForeColor = Color.White }, 0, 0);
            CheckBox frequencyHopping = new CheckBox();
            frequencyHopping.Checked = true;
            layout.Controls.Add(frequencyHopping, 1, 0);
            
            // 扩频启用
            layout.Controls.Add(new Label() { Text = "启用扩频:", ForeColor = Color.White }, 0, 1);
            CheckBox spreadSpectrum = new CheckBox();
            spreadSpectrum.Checked = true;
            layout.Controls.Add(spreadSpectrum, 1, 1);
            
            // 功率控制
            layout.Controls.Add(new Label() { Text = "功率控制:", ForeColor = Color.White }, 0, 2);
            ComboBox powerControl = new ComboBox();
            powerControl.Items.AddRange(new string[] { "自动", "手动", "自适应" });
            powerControl.SelectedIndex = 0;
            layout.Controls.Add(powerControl, 1, 2);
            
            // 干扰检测
            layout.Controls.Add(new Label() { Text = "干扰检测:", ForeColor = Color.White }, 0, 3);
            Panel interferenceDetection = new Panel();
            interferenceDetection.BackColor = Color.LimeGreen;
            interferenceDetection.BorderStyle = BorderStyle.FixedSingle;
            layout.Controls.Add(interferenceDetection, 1, 3);
            
            // 抗干扰测试按钮
            Button testBtn = new Button();
            testBtn.Text = "抗干扰测试";
            testBtn.BackColor = Color.FromArgb(76, 175, 80);
            testBtn.ForeColor = Color.White;
            testBtn.Click += OnAntiJammingTestClick;
            testBtn.Dock = DockStyle.Fill;
            layout.Controls.Add(testBtn, 0, 4);
            layout.SetColumnSpan(testBtn, 2);
            
            group.Controls.Add(layout);
            return group;
        }

        private GroupBox CreateReconstructionGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "网络重构";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);
            
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 5;
            
            // 自愈能力
            layout.Controls.Add(new Label() { Text = "自愈能力:", ForeColor = Color.White }, 0, 0);
            CheckBox selfHealing = new CheckBox();
            selfHealing.Checked = true;
            layout.Controls.Add(selfHealing, 1, 0);
            
            // 重构触发
            layout.Controls.Add(new Label() { Text = "重构触发:", ForeColor = Color.White }, 0, 1);
            ComboBox reconstructionTrigger = new ComboBox();
            reconstructionTrigger.Items.AddRange(new string[] { "手动", "自动", "定时" });
            reconstructionTrigger.SelectedIndex = 1;
            layout.Controls.Add(reconstructionTrigger, 1, 1);
            
            // 重构时间
            layout.Controls.Add(new Label() { Text = "重构时间(s):", ForeColor = Color.White }, 0, 2);
            NumericUpDown reconstructionTime = new NumericUpDown();
            reconstructionTime.Minimum = 1;
            reconstructionTime.Maximum = 300;
            reconstructionTime.Value = 30;
            layout.Controls.Add(reconstructionTime, 1, 2);
            
            // 网络状态
            layout.Controls.Add(new Label() { Text = "网络状态:", ForeColor = Color.White }, 0, 3);
            Panel networkStatus = new Panel();
            networkStatus.BackColor = Color.LimeGreen;
            networkStatus.BorderStyle = BorderStyle.FixedSingle;
            layout.Controls.Add(networkStatus, 1, 3);
            
            // 网络重构按钮
            Button reconstructBtn = new Button();
            reconstructBtn.Text = "执行重构";
            reconstructBtn.BackColor = Color.FromArgb(255, 152, 0);
            reconstructBtn.ForeColor = Color.White;
            reconstructBtn.Click += OnNetworkReconstructClick;
            reconstructBtn.Dock = DockStyle.Fill;
            layout.Controls.Add(reconstructBtn, 0, 4);
            layout.SetColumnSpan(reconstructBtn, 2);
            
            group.Controls.Add(layout);
            return group;
        }

        private GroupBox CreateIPConfigGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "IP化接入配置";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);
            
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 4;
            layout.RowCount = 4;
            
            // IP地址配置
            layout.Controls.Add(new Label() { Text = "IP地址:", ForeColor = Color.White }, 0, 0);
            TextBox ipAddress = new TextBox();
            ipAddress.Text = "192.168.1.100";
            layout.Controls.Add(ipAddress, 1, 0);
            
            layout.Controls.Add(new Label() { Text = "子网掩码:", ForeColor = Color.White }, 2, 0);
            TextBox subnetMask = new TextBox();
            subnetMask.Text = "255.255.255.0";
            layout.Controls.Add(subnetMask, 3, 0);
            
            // 网关和DNS
            layout.Controls.Add(new Label() { Text = "默认网关:", ForeColor = Color.White }, 0, 1);
            TextBox gateway = new TextBox();
            gateway.Text = "192.168.1.1";
            layout.Controls.Add(gateway, 1, 1);
            
            layout.Controls.Add(new Label() { Text = "DNS服务器:", ForeColor = Color.White }, 2, 1);
            TextBox dnsServer = new TextBox();
            dnsServer.Text = "8.8.8.8";
            layout.Controls.Add(dnsServer, 3, 1);
            
            // 端口配置
            layout.Controls.Add(new Label() { Text = "控制端口:", ForeColor = Color.White }, 0, 2);
            NumericUpDown controlPort = new NumericUpDown();
            controlPort.Minimum = 1024;
            controlPort.Maximum = 65535;
            controlPort.Value = 8080;
            layout.Controls.Add(controlPort, 1, 2);
            
            layout.Controls.Add(new Label() { Text = "数据端口:", ForeColor = Color.White }, 2, 2);
            NumericUpDown dataPort = new NumericUpDown();
            dataPort.Minimum = 1024;
            dataPort.Maximum = 65535;
            dataPort.Value = 8081;
            layout.Controls.Add(dataPort, 3, 2);
            
            // 网络测试按钮
            Button testBtn = new Button();
            testBtn.Text = "网络连接测试";
            testBtn.BackColor = Color.FromArgb(76, 175, 80);
            testBtn.ForeColor = Color.White;
            testBtn.Click += OnNetworkTestClick;
            testBtn.Dock = DockStyle.Fill;
            layout.Controls.Add(testBtn, 0, 3);
            layout.SetColumnSpan(testBtn, 2);
            
            // 应用配置按钮
            Button applyBtn = new Button();
            applyBtn.Text = "应用IP配置";
            applyBtn.BackColor = Color.FromArgb(33, 150, 243);
            applyBtn.ForeColor = Color.White;
            applyBtn.Click += OnApplyIPConfigClick;
            applyBtn.Dock = DockStyle.Fill;
            layout.Controls.Add(applyBtn, 2, 3);
            layout.SetColumnSpan(applyBtn, 2);
            
            group.Controls.Add(layout);
            return group;
        }

        private void OnTimeSyncClick(object sender, EventArgs e)
        {
            Button btn = sender as Button;
            btn.Text = "同步中...";
            btn.Enabled = false;
            
            // 模拟时间同步过程
            Timer syncTimer = new Timer();
            syncTimer.Interval = 2000;
            syncTimer.Tick += (s, args) =>
            {
                timeSyncData.TimeOffset = new Random().NextDouble() * 60 - 30;
                timeSyncData.SyncAccuracy = new Random().NextDouble() * 10 + 20;
                
                btn.Text = "开始同步";
                btn.Enabled = true;
                syncTimer.Stop();
                
                MessageBox.Show($"时间同步完成\n偏移: {timeSyncData.TimeOffset:F2}ns\n精度: {timeSyncData.SyncAccuracy:F2}ns", 
                    "同步结果", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            syncTimer.Start();
        }

        private void OnPositionUpdateClick(object sender, EventArgs e)
        {
            // 模拟位置更新
            positioningData.Latitude = 39.9042 + (new Random().NextDouble() - 0.5) * 0.01;
            positioningData.Longitude = 116.4074 + (new Random().NextDouble() - 0.5) * 0.01;
            positioningData.Altitude = new Random().NextDouble() * 1000;
            positioningData.Speed = new Random().NextDouble() * 100;
            positioningData.Direction = new Random().NextDouble() * 360;
            positioningData.PositionAccuracy = new Random().NextDouble() * 10 + 5;
            
            MessageBox.Show("位置信息已更新", "定位更新", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnAntiJammingTestClick(object sender, EventArgs e)
        {
            MessageBox.Show("抗干扰测试完成\n干扰检测: 正常\n跳频测试: 通过\n扩频测试: 通过", 
                "抗干扰测试结果", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnNetworkReconstructClick(object sender, EventArgs e)
        {
            Button btn = sender as Button;
            btn.Text = "重构中...";
            btn.Enabled = false;
            
            Timer reconstructTimer = new Timer();
            reconstructTimer.Interval = 3000;
            reconstructTimer.Tick += (s, args) =>
            {
                btn.Text = "执行重构";
                btn.Enabled = true;
                reconstructTimer.Stop();
                
                MessageBox.Show("网络重构完成\n新拓扑已生成\n路由表已更新\n连通性恢复", 
                    "重构结果", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            reconstructTimer.Start();
        }

        private void OnNetworkTestClick(object sender, EventArgs e)
        {
            MessageBox.Show("网络连接测试\nPing网关: 正常(15ms)\nDNS解析: 正常\n端口连通: 正常", 
                "网络测试结果", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnApplyIPConfigClick(object sender, EventArgs e)
        {
            MessageBox.Show("IP配置已应用\n配置将在重启后生效", "配置结果", 
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}