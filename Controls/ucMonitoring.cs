using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using BroadbandDataLinkHMI.Managers;
using BroadbandDataLinkHMI.Models;

namespace BroadbandDataLinkHMI.Controls
{
    public partial class ucMonitoring : UserControl
    {
        private MonitoringManager monitoringManager;
        private Timer updateTimer;
        private Random _rand; // 全局随机数生成器
        private ListView _linkQualityList; // 保存ListView引用，用于实时刷新

        // 设备状态相关变量（用于存储和刷新电压/温度）
        private Dictionary<string, Label> _voltageLabels = new Dictionary<string, Label>();
        private Dictionary<string, Label> _temperatureLabels = new Dictionary<string, Label>();

        public ucMonitoring()
        {
            InitializeComponent();
            monitoringManager = new MonitoringManager();
            _rand = new Random(); // 初始化全局随机数
            InitializeControls();
            SetupEventHandlers();
        }

        private void InitializeControls()
        {
            this.BackColor = Color.FromArgb(30, 30, 30);

            // 创建主布局
            TableLayoutPanel mainLayout = new TableLayoutPanel();
            mainLayout.Dock = DockStyle.Fill;
            mainLayout.ColumnCount = 2;
            mainLayout.RowCount = 2;
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70F));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 60F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));

            // 链路质量监控组
            GroupBox linkQualityGroup = CreateLinkQualityGroup();
            mainLayout.Controls.Add(linkQualityGroup, 0, 0);

            // 设备状态监控组
            GroupBox deviceStatusGroup = CreateDeviceStatusGroup();
            mainLayout.Controls.Add(deviceStatusGroup, 1, 0);

            this.Controls.Add(mainLayout);

            // 设置定时器
            updateTimer = new Timer();
            updateTimer.Interval = 1000; // 1秒刷新一次
            updateTimer.Tick += OnUpdateTimer;
            updateTimer.Start();
        }

        private GroupBox CreateLinkQualityGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "链路质量监控";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 4;

            // 链路质量列表
            _linkQualityList = new ListView(); // 赋值给全局变量
            _linkQualityList.Dock = DockStyle.Fill;
            _linkQualityList.View = View.Details;
            _linkQualityList.BackColor = Color.FromArgb(30, 30, 30);
            _linkQualityList.ForeColor = Color.White;
            _linkQualityList.FullRowSelect = true;
            _linkQualityList.GridLines = true;

            // 修改列：删除“信号强度”和“吞吐量”
            _linkQualityList.Columns.Add("节点ID", 100);
            _linkQualityList.Columns.Add("接收功率(dBm)", 120);
            _linkQualityList.Columns.Add("信噪比(dB)", 100);
            _linkQualityList.Columns.Add("误码率", 90);
            _linkQualityList.Columns.Add("丢包率", 90);
            _linkQualityList.Columns.Add("延迟(ms)", 90);
            _linkQualityList.Columns.Add("质量等级", 90);

            // 初始化加载数据
            AddSampleLinkQualityData(_linkQualityList);

            layout.Controls.Add(_linkQualityList, 0, 0);
            layout.SetColumnSpan(_linkQualityList, 2);

            // 质量统计
            Panel qualityStats = new Panel();
            qualityStats.Dock = DockStyle.Fill;
            qualityStats.BackColor = Color.FromArgb(45, 45, 48);
            qualityStats.Paint += OnQualityStatsPaint;
            layout.Controls.Add(qualityStats, 1, 1);

            group.Controls.Add(layout);
            return group;
        }

        private GroupBox CreateDeviceStatusGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "设备状态监控";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 3; // 调整为3列：模块名称 | 电压 | 温度（移除状态指示灯列）
            layout.RowCount = 8;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F)); // 模块名称
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F)); // 电压
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F)); // 温度

            // 设备子系统列表
            List<string> subsystems = new List<string>
                {
                    "射频模块", "基带模块", "控制模块", "电源模块",
                    "天线模块", "存储模块", "接口模块"
                };

            int row = 0;
            foreach (var subsystem in subsystems)
            {
                // 1. 模块名称标签
                Label nameLabel = new Label()
                {
                    Text = subsystem + ":",
                    ForeColor = Color.White,
                    TextAlign = ContentAlignment.MiddleRight,
                    Dock = DockStyle.Fill
                };
                layout.Controls.Add(nameLabel, 0, row);

                // 2. 工作电压标签（初始值）
                Label voltageLabel = new Label()
                {
                    Text = GetRandomVoltage(subsystem),
                    ForeColor = Color.LightSkyBlue,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Dock = DockStyle.Fill
                };
                layout.Controls.Add(voltageLabel, 1, row);
                _voltageLabels[subsystem] = voltageLabel;

                // 3. 工作温度标签（初始值）
                Label temperatureLabel = new Label()
                {
                    Text = GetRandomTemperature(subsystem),
                    ForeColor = Color.Orange,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Dock = DockStyle.Fill
                };
                layout.Controls.Add(temperatureLabel, 2, row);
                _temperatureLabels[subsystem] = temperatureLabel;

                row++;
            }

            group.Controls.Add(layout);
            return group;
        }

        // 生成各模块随机工作电压（不同模块电压区间不同）
        private string GetRandomVoltage(string subsystem)
        {
            double voltage = 0;
            switch (subsystem)
            {
                case "电源模块":
                    voltage = Math.Round(12.0 + (_rand.NextDouble() - 0.5) * 0.4, 2); // 11.8~12.2V
                    break;
                case "射频模块":
                case "基带模块":
                    voltage = Math.Round(5.0 + (_rand.NextDouble() - 0.5) * 0.2, 2); // 4.9~5.1V
                    break;
                case "控制模块":

                default: // 其他模块
                    voltage = Math.Round(3.3 + (_rand.NextDouble() - 0.5) * 0.2, 2); // 3.2~3.4V
                    break;
            }
            return $"{voltage}V";
        }

        // 生成各模块随机工作温度（不同模块温度区间不同）
        private string GetRandomTemperature(string subsystem)
        {
            double temp = 0;
            switch (subsystem)
            {
                case "射频模块":
                    temp = Math.Round(45.0 + (_rand.NextDouble() - 0.5) * 4.0, 1); // 43~47℃
                    break;
                case "电源模块":
                    temp = Math.Round(40.0 + (_rand.NextDouble() - 0.5) * 3.0, 1); // 38.5~41.5℃
                    break;
                case "基带模块":
                    temp = Math.Round(38.0 + (_rand.NextDouble() - 0.5) * 2.0, 1); // 37~39℃
                    break;
                default: // 其他模块
                    temp = Math.Round(35.0 + (_rand.NextDouble() - 0.5) * 2.0, 1); // 34~36℃
                    break;
            }
            return $"{temp}℃";
        }

        // 修改：删除信号强度和吞吐量列，接收功率约为 -25dBm，延迟波动但最大不超过70ms
        private void AddSampleLinkQualityData(ListView listView)
        {
            // 清空原有数据
            listView.Items.Clear();

            // 前两个节点：真实节点
            for (int i = 0; i < 2; i++)
            {
                string nodeId = $"NODE{(i + 1):D3}";

                // 每个节点的基准值（可根据需要调整）
                double[] baseSNR = { 28.0, 26.0 }; // 2个真实节点的基准信噪比

                // 1. 接收功率：以 -25dBm 为中心，±1dB 浮动
                double rxBase = -25.0;
                double rxOffset = (_rand.NextDouble() - 0.5) * 2.0; // -1 ~ +1
                double rxPower = Math.Round(rxBase + rxOffset, 1);

                // 2. 信噪比：基准值 ±0.5 浮动（稍大波动）
                double snrOffset = (_rand.NextDouble() - 0.5) * 1.0; // -0.5 ~ +0.5
                double snr = Math.Round(baseSNR[i] + snrOffset, 1);

                // 3. 误码率：固定0（示例）
                double ber = 0.0;

                // 4. 丢包率：固定0（示例）
                double plr = 0.0;

                // 5. 延迟：以60ms为基准，±10ms波动，且上限不超过70ms
                double baseLatency = 60.0;
                double latencyOffset = (_rand.NextDouble() - 0.5) * 20.0; // -10 ~ +10
                double latency = Math.Round(baseLatency + latencyOffset, 1);
                if (latency > 70.0) latency = 70.0;
                if (latency < 0.0) latency = 0.0;

                // 质量等级
                string qualityLevel = "良好";

                // 创建列表项（按新列顺序添加子项）
                ListViewItem item = new ListViewItem(nodeId);
                item.SubItems.Add($"{rxPower:F1}"); // 接收功率
                item.SubItems.Add($"{snr:F1}"); // 信噪比
                item.SubItems.Add($"{ber:E3}"); // 误码率
                item.SubItems.Add($"{plr:P1}"); // 丢包率
                item.SubItems.Add($"{latency:F1}"); // 延迟（确保不超过70）
                item.SubItems.Add(qualityLevel); // 质量等级

                listView.Items.Add(item);
            }

            // 后两个节点：虚拟节点（不显示接收功率/信噪比/误码率/丢包率等）
            for (int i = 2; i < 4; i++)
            {
                string nodeId = $"NODE{(i + 1):D3}(虚拟)";

                string notAvailable = "-";

                ListViewItem item = new ListViewItem(nodeId);
                item.SubItems.Add(notAvailable); // 接收功率
                item.SubItems.Add(notAvailable); // 信噪比
                item.SubItems.Add(notAvailable); // 误码率
                item.SubItems.Add(notAvailable); // 丢包率
                item.SubItems.Add(notAvailable); // 延迟
                item.SubItems.Add(notAvailable); // 质量等级

                item.ForeColor = Color.Gray;

                listView.Items.Add(item);
            }
        }

        private void OnQualityStatsPaint(object sender, PaintEventArgs e)
        {
            Panel panel = sender as Panel;
            if (panel == null) return;

            Graphics g = e.Graphics;

            // 绘制质量统计饼图（只统计真实节点）
            int centerX = panel.Width / 2;
            int centerY = panel.Height / 2;
            int radius = Math.Min(panel.Width, panel.Height) / 3;

            // 示例数据（只包括真实节点）
            Dictionary<string, int> qualityStats = new Dictionary<string, int>
                {
                    { "优秀", 60 },
                    { "良好", 25 },
                    { "一般", 10 },
                    { "较差", 5 }
                };

            Color[] colors = { Color.LimeGreen, Color.Yellow, Color.Orange, Color.Red };

            float startAngle = 0;
            int colorIndex = 0;

            foreach (var stat in qualityStats)
            {
                float sweepAngle = stat.Value * 3.6f; // 360度 * 百分比

                using (SolidBrush brush = new SolidBrush(colors[colorIndex]))
                {
                    g.FillPie(brush, centerX - radius, centerY - radius,
                        radius * 2, radius * 2, startAngle, sweepAngle);
                }

                // 添加标签
                float labelAngle = startAngle + sweepAngle / 2;
                float labelX = centerX + (float)(radius * 0.7 * Math.Cos(labelAngle * Math.PI / 180));
                float labelY = centerY + (float)(radius * 0.7 * Math.Sin(labelAngle * Math.PI / 180));

                g.DrawString($"{stat.Key}\n{stat.Value}%",
                    SystemFonts.DefaultFont, Brushes.White, labelX - 20, labelY - 10);

                startAngle += sweepAngle;
                colorIndex++;
            }

            // 绘制边框
            g.DrawEllipse(Pens.White, centerX - radius, centerY - radius, radius * 2, radius * 2);

            // 添加说明
            g.DrawString("质量统计 (仅真实节点)",
                SystemFonts.DefaultFont, Brushes.White, centerX - 50, centerY - radius - 20);
            g.DrawString("虚拟节点: 不参与统计",
                new Font("微软雅黑", 8F), Brushes.Gray, centerX - 40, centerY + radius + 5);
        }

        private void SetupEventHandlers()
        {
            monitoringManager.MonitoringDataUpdated += OnMonitoringDataUpdated;
        }

        private void OnMonitoringDataUpdated(object sender, MonitoringDataUpdatedEventArgs e)
        {
            // 更新监控数据显示
            this.Invoke(new Action(() =>
            {
                // 刷新界面显示
                this.Invalidate();
            }));
        }

        // 修改定时器逻辑：每秒刷新链路质量数据+设备电压/温度
        private void OnUpdateTimer(object sender, EventArgs e)
        {
            // 1. 刷新链路质量数据（含接收功率）
            if (_linkQualityList != null && !_linkQualityList.IsDisposed)
            {
                AddSampleLinkQualityData(_linkQualityList);
            }

            // 2. 刷新设备电压和温度（每秒更新）
            foreach (var subsystem in _voltageLabels.Keys)
            {
                _voltageLabels[subsystem].Text = GetRandomVoltage(subsystem);
                _temperatureLabels[subsystem].Text = GetRandomTemperature(subsystem);
            }

            // 刷新其他UI元素
            this.Invalidate();
        }
    }
}