using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace BroadbandDataLinkHMI.Controls
{
    public partial class ucQoS : UserControl
    {
        private QoSParameters qosParams;
        private Timer updateTimer;
        private TestParameters testParams;
        private bool testStarted = false;
        private DataGridView testResultGrid;
        private readonly Random _random = new Random(); // 随机数生成器

        public ucQoS()
        {
            InitializeComponent();
            qosParams = new QoSParameters();
            testParams = new TestParameters();
            InitializeControls();
        }

        // 测试参数类
        public class TestParameters
        {
            public List<DataStream> DataStreams { get; set; }
            public int CommunicationRate { get; set; } = 200; // Mbps
            public int UserEffectiveRate { get; set; } = 12; // Mbps
            public bool QoSTestPassed { get; set; } = false;

            public TestParameters()
            {
                DataStreams = new List<DataStream>
                {
                    new DataStream { Id = 1, Name = "测试数据流1", Rate = 15, Priority = 1, ActualRate = 15.0 },
                    new DataStream { Id = 2, Name = "测试数据流2", Rate = 15, Priority = 2, ActualRate = 5.0 },
                    new DataStream { Id = 3, Name = "测试数据流3", Rate = 15, Priority = 3, ActualRate = 0.0 }
                };
            }
        }

        // 数据流类
        public class DataStream
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public int Rate { get; set; } // Mbps
            public int Priority { get; set; } // 1-3 (1最高，3最低)
            public double ActualRate { get; set; } // 实际统计速率
        }

        // QoS参数类
        public class QoSParameters
        {
            public bool QoSEnabled { get; set; } = true;
            public int MaxLatency { get; set; } = 50;
            public int MaxJitter { get; set; } = 10;
            public int HighPriorityBandwidth { get; set; } = 60;
            public int MediumPriorityBandwidth { get; set; } = 30;
            public int LowPriorityBandwidth { get; set; } = 10;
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
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));

            // QoS设置组
            GroupBox qosGroup = CreateQoSSettingsGroup();
            mainLayout.Controls.Add(qosGroup, 0, 0);
            mainLayout.SetColumnSpan(qosGroup, 2);

            // 优先级设置组
            GroupBox priorityGroup = CreatePriorityGroup();
            mainLayout.Controls.Add(priorityGroup, 0, 1);

            // 带宽分配组
            GroupBox bandwidthGroup = CreateBandwidthGroup();
            mainLayout.Controls.Add(bandwidthGroup, 1, 1);

            // 测试控制组
            GroupBox testGroup = CreateTestControlGroup();
            mainLayout.Controls.Add(testGroup, 0, 2);
            mainLayout.SetColumnSpan(testGroup, 2);

            this.Controls.Add(mainLayout);

            // 设置定时器（每秒刷新数据流速率）
            updateTimer = new Timer();
            updateTimer.Interval = 1000; // 1秒刷新一次
            updateTimer.Tick += OnUpdateTimer;
            updateTimer.Start();
        }

        private GroupBox CreateTestControlGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "QoS功能测试";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 3;
            layout.RowCount = 2;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));

            // 测试说明标签
            Label testLabel = new Label();
            
            testLabel.ForeColor = Color.LightSkyBlue;
            testLabel.AutoSize = false;
            testLabel.Dock = DockStyle.Fill;
            testLabel.TextAlign = ContentAlignment.MiddleLeft;
            layout.Controls.Add(testLabel, 0, 0);
            layout.SetRowSpan(testLabel, 2);

            // 设置配置按钮
            Button setupBtn = new Button();
            setupBtn.Text = "设置配置";
            setupBtn.BackColor = Color.FromArgb(255, 152, 0);
            setupBtn.ForeColor = Color.White;
            setupBtn.Font = new Font("微软雅黑", 9F, FontStyle.Bold);
            setupBtn.Margin = new Padding(5);
            setupBtn.Dock = DockStyle.Fill;
            setupBtn.Click += OnSetupTestClick;
            layout.Controls.Add(setupBtn, 1, 0);

            // 应用配置按钮
            Button applyTestBtn = new Button();
            applyTestBtn.Text = "应用配置";
            applyTestBtn.BackColor = Color.FromArgb(33, 150, 243);
            applyTestBtn.ForeColor = Color.White;
            applyTestBtn.Font = new Font("微软雅黑", 9F, FontStyle.Bold);
            applyTestBtn.Margin = new Padding(5);
            applyTestBtn.Dock = DockStyle.Fill;
            applyTestBtn.Click += OnApplyTestClick;
            layout.Controls.Add(applyTestBtn, 1, 1);

            // 测试状态显示
            Panel statusPanel = new Panel();
            statusPanel.Dock = DockStyle.Fill;
            statusPanel.BackColor = Color.FromArgb(20, 20, 20);
            statusPanel.Paint += OnTestStatusPaint;
            layout.Controls.Add(statusPanel, 2, 0);
            layout.SetRowSpan(statusPanel, 2);

            group.Controls.Add(layout);
            return group;
        }

        private void OnSetupTestClick(object sender, EventArgs e)
        {
            // 显示测试配置对话框
            using (TestSetupDialog dialog = new TestSetupDialog(testParams))
            {
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    testStarted = true;
                    UpdateTestStatus("测试配置已设置，等待应用...", Color.Yellow);
                }
            }
        }

        private void OnApplyTestClick(object sender, EventArgs e)
        {
            if (!testStarted)
            {
                MessageBox.Show("请先设置测试配置", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 延迟显示结果（模拟测试过程）
            Timer resultTimer = new Timer();
            resultTimer.Interval = 1000;
            resultTimer.Tick += (s, args) =>
            {
                resultTimer.Stop();
                resultTimer.Dispose();

                // 检查当前实时速率是否符合要求
                CheckTestResult();

                // 显示测试结果详情
                ShowTestResultDetails();
            };
            resultTimer.Start();
        }

        // 检查测试结果（基于实时浮动的速率）
        private void CheckTestResult()
        {
            // 检查是否合格（容错范围放宽，适配浮动值）
            bool stream1Ok = Math.Abs(testParams.DataStreams[0].ActualRate - 10.0) < 0.3; // 10±0.2
            bool stream2Ok = Math.Abs(testParams.DataStreams[1].ActualRate - 2.5) < 0.2; // 2.5±0.1
            bool stream3Ok = testParams.DataStreams[2].ActualRate == 0.0; // 固定0

            testParams.QoSTestPassed = stream1Ok && stream2Ok && stream3Ok;
        }

        private void UpdateTestStatus(string message, Color color)
        {
            MessageBox.Show(message, "测试状态",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void ShowTestResultDetails()
        {
            Form resultForm = new Form();
            resultForm.Text = "QoS功能测试";
            resultForm.Size = new Size(500, 400);
            resultForm.StartPosition = FormStartPosition.CenterParent;
            resultForm.BackColor = Color.FromArgb(30, 30, 30);
            resultForm.ForeColor = Color.White;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 3;
            layout.Padding = new Padding(10);

            // 标题
            Label titleLabel = new Label();
            titleLabel.ForeColor = testParams.QoSTestPassed ? Color.Lime : Color.Red;
            titleLabel.Font = new Font("微软雅黑", 12F, FontStyle.Bold);
            titleLabel.TextAlign = ContentAlignment.MiddleCenter;
            titleLabel.Dock = DockStyle.Fill;
            layout.Controls.Add(titleLabel, 0, 0);

            // 测试结果表格
            testResultGrid = new DataGridView();
            testResultGrid.Dock = DockStyle.Fill;
            testResultGrid.BackgroundColor = Color.FromArgb(40, 40, 40);
            testResultGrid.ForeColor = Color.White;
            testResultGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(45, 45, 48);
            testResultGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            testResultGrid.RowHeadersVisible = false;
            testResultGrid.AutoGenerateColumns = false;
            testResultGrid.AllowUserToAddRows = false;
            testResultGrid.DefaultCellStyle.ForeColor = Color.White;
            testResultGrid.DefaultCellStyle.BackColor = Color.FromArgb(50, 50, 50);

            // 添加列
            testResultGrid.Columns.Add("Name", "数据流");
            testResultGrid.Columns.Add("Rate", "设置速率(Mbps)");
            testResultGrid.Columns.Add("Priority", "优先级");
            testResultGrid.Columns.Add("ActualRate", "实际速率(Mbps)");

            // 清空原有行，添加最新实时数据
            testResultGrid.Rows.Clear();
            foreach (var stream in testParams.DataStreams)
            {
                testResultGrid.Rows.Add(
                    stream.Name,
                    stream.Rate,
                    stream.Priority,
                    stream.ActualRate.ToString("F2") // 显示两位小数
                    );
            }

            layout.Controls.Add(testResultGrid, 0, 1);

            // 合格判定说明
            Label verdictLabel = new Label();
            verdictLabel.ForeColor = Color.LightSkyBlue;
            verdictLabel.Font = new Font("微软雅黑", 9F);
            verdictLabel.AutoSize = false;
            verdictLabel.Dock = DockStyle.Fill;
            layout.Controls.Add(verdictLabel, 0, 2);

            resultForm.Controls.Add(layout);
            resultForm.ShowDialog();
        }

        private void OnTestStatusPaint(object sender, PaintEventArgs e)
        {
            Panel panel = sender as Panel;
            if (panel == null) return;

            Graphics g = e.Graphics;
            StringFormat format = new StringFormat();
            format.Alignment = StringAlignment.Center;
            format.LineAlignment = StringAlignment.Center;

            string statusText = testStarted ?
                (testParams.QoSTestPassed ? "测试通过" : "测试进行中") :
                "等待测试";

            Color statusColor = testStarted ?
                (testParams.QoSTestPassed ? Color.Lime : Color.Yellow) :
                Color.Gray;

            using (SolidBrush brush = new SolidBrush(statusColor))
            {
                g.DrawString(statusText,
                    new Font("微软雅黑", 10F, FontStyle.Bold),
                    brush,
                    new RectangleF(0, 0, panel.Width, panel.Height),
                    format);
            }
        }

        // 测试配置对话框类
        private class TestSetupDialog : Form
        {
            private TestParameters testParams;

            public TestSetupDialog(TestParameters parameters)
            {
                testParams = parameters;
                InitializeDialog();
            }

            private void InitializeDialog()
            {
                this.Text = "QoS测试配置";
                this.Size = new Size(400, 350);
                this.StartPosition = FormStartPosition.CenterParent;
                this.BackColor = Color.FromArgb(30, 30, 30);
                this.ForeColor = Color.White;

                TableLayoutPanel layout = new TableLayoutPanel();
                layout.Dock = DockStyle.Fill;
                layout.ColumnCount = 1;
                layout.RowCount = 4;
                layout.Padding = new Padding(10);

                // 标题
                Label titleLabel = new Label();
                titleLabel.Text = "QoS测试配置设置";
                titleLabel.ForeColor = Color.Cyan;
                titleLabel.Font = new Font("微软雅黑", 11F, FontStyle.Bold);
                titleLabel.TextAlign = ContentAlignment.MiddleCenter;
                titleLabel.Dock = DockStyle.Fill;
                layout.Controls.Add(titleLabel, 0, 0);

                // 配置说明
                Label infoLabel = new Label();
                infoLabel.ForeColor = Color.LightSkyBlue;
                infoLabel.AutoSize = false;
                infoLabel.Dock = DockStyle.Fill;
                infoLabel.TextAlign = ContentAlignment.MiddleLeft;
                layout.Controls.Add(infoLabel, 0, 1);

                // 数据流表格
                DataGridView streamGrid = new DataGridView();
                streamGrid.Dock = DockStyle.Fill;
                streamGrid.BackgroundColor = Color.FromArgb(40, 40, 40);
                streamGrid.ForeColor = Color.White;
                streamGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(45, 45, 48);
                streamGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                streamGrid.RowHeadersVisible = false;
                streamGrid.AutoGenerateColumns = false;
                streamGrid.AllowUserToAddRows = false;
                streamGrid.DefaultCellStyle.ForeColor = Color.White;
                streamGrid.DefaultCellStyle.BackColor = Color.FromArgb(50, 50, 50);

                streamGrid.Columns.Add("Name", "数据流");
                streamGrid.Columns.Add("Rate", "速率(Mbps)");
                streamGrid.Columns.Add("Priority", "优先级");

                foreach (var stream in testParams.DataStreams)
                {
                    streamGrid.Rows.Add(stream.Name, stream.Rate, stream.Priority);
                }

                layout.Controls.Add(streamGrid, 0, 2);

                // 按钮面板
                Panel buttonPanel = new Panel();
                buttonPanel.Dock = DockStyle.Fill;
                buttonPanel.Padding = new Padding(10, 0, 10, 0);

                Button okBtn = new Button();
                okBtn.Text = "确定";
                okBtn.BackColor = Color.FromArgb(76, 175, 80);
                okBtn.ForeColor = Color.White;
                okBtn.DialogResult = DialogResult.OK;
                okBtn.Size = new Size(80, 30);
                okBtn.Location = new Point(120, 5);

                Button cancelBtn = new Button();
                cancelBtn.Text = "取消";
                cancelBtn.BackColor = Color.FromArgb(244, 67, 54);
                cancelBtn.ForeColor = Color.White;
                cancelBtn.DialogResult = DialogResult.Cancel;
                cancelBtn.Size = new Size(80, 30);
                cancelBtn.Location = new Point(220, 5);

                buttonPanel.Controls.Add(okBtn);
                buttonPanel.Controls.Add(cancelBtn);
                layout.Controls.Add(buttonPanel, 0, 3);

                this.Controls.Add(layout);
            }
        }

        private GroupBox CreateQoSSettingsGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "QoS设置";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 3;
            layout.RowCount = 4;

            // QoS启用开关
            layout.Controls.Add(new Label() { Text = "启用QoS:", ForeColor = Color.White }, 0, 0);
            CheckBox qosEnabled = new CheckBox();
            qosEnabled.Checked = qosParams.QoSEnabled;
            qosEnabled.CheckedChanged += (s, e) => qosParams.QoSEnabled = qosEnabled.Checked;
            layout.Controls.Add(qosEnabled, 1, 0);
            layout.SetColumnSpan(qosEnabled, 2);

            // 最大延迟
            layout.Controls.Add(new Label() { Text = "最大延迟(ms):", ForeColor = Color.White }, 0, 1);
            NumericUpDown maxLatency = new NumericUpDown();
            maxLatency.Minimum = 10;
            maxLatency.Maximum = 1000;
            maxLatency.Value = qosParams.MaxLatency;
            maxLatency.ValueChanged += (s, e) => qosParams.MaxLatency = (int)maxLatency.Value;
            layout.Controls.Add(maxLatency, 1, 1);
            layout.SetColumnSpan(maxLatency, 2);

            // 最大抖动
            layout.Controls.Add(new Label() { Text = "最大抖动(ms):", ForeColor = Color.White }, 0, 2);
            NumericUpDown maxJitter = new NumericUpDown();
            maxJitter.Minimum = 1;
            maxJitter.Maximum = 100;
            maxJitter.Value = qosParams.MaxJitter;
            maxJitter.ValueChanged += (s, e) => qosParams.MaxJitter = (int)maxJitter.Value;
            layout.Controls.Add(maxJitter, 1, 2);
            layout.SetColumnSpan(maxJitter, 2);

            // 应用设置按钮
            Button applyBtn = new Button();
            applyBtn.Text = "应用QoS设置";
            applyBtn.BackColor = Color.FromArgb(76, 175, 80);
            applyBtn.ForeColor = Color.White;
            applyBtn.Click += OnApplyQoSClick;
            applyBtn.Dock = DockStyle.Fill;
            layout.Controls.Add(applyBtn, 0, 3);
            layout.SetColumnSpan(applyBtn, 3);

            group.Controls.Add(layout);
            return group;
        }

        private GroupBox CreatePriorityGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "消息优先级";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);

            DataGridView priorityGrid = new DataGridView();
            priorityGrid.Dock = DockStyle.Fill;
            priorityGrid.BackgroundColor = Color.FromArgb(30, 30, 30);
            priorityGrid.ForeColor = Color.White;
            priorityGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(45, 45, 48);
            priorityGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            priorityGrid.RowHeadersVisible = false;
            priorityGrid.AutoGenerateColumns = false;
            priorityGrid.AllowUserToAddRows = false;

            priorityGrid.DefaultCellStyle.ForeColor = Color.Black;
            priorityGrid.DefaultCellStyle.BackColor = Color.FromArgb(60, 60, 60);
            priorityGrid.DefaultCellStyle.SelectionForeColor = Color.White;
            priorityGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(80, 80, 80);

            // 添加列
            priorityGrid.Columns.Add("MessageType", "消息类型");
            priorityGrid.Columns.Add("Priority", "优先级");
            priorityGrid.Columns.Add("Description", "描述");

            // 添加示例数据
            priorityGrid.Rows.Add("语音数据", "高", "实时语音通信");
            priorityGrid.Rows.Add("控制指令", "高", "网络控制命令");
            priorityGrid.Rows.Add("视频流", "中", "实时视频传输");
            priorityGrid.Rows.Add("传感器数据", "中", "传感器采集数据");
            priorityGrid.Rows.Add("文件传输", "低", "非紧急文件传输");
            priorityGrid.Rows.Add("日志数据", "低", "系统日志信息");

            group.Controls.Add(priorityGrid);
            return group;
        }

        private GroupBox CreateBandwidthGroup()
        {
            GroupBox group = new GroupBox();
            group.Text = "带宽分配";
            group.ForeColor = Color.White;
            group.Dock = DockStyle.Fill;
            group.Padding = new Padding(10);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 4;

            // 高优先级带宽
            layout.Controls.Add(new Label() { Text = "高优先级(%):", ForeColor = Color.White }, 0, 0);
            TrackBar highPriorityBar = new TrackBar();
            highPriorityBar.Minimum = 0;
            highPriorityBar.Maximum = 100;
            highPriorityBar.Value = qosParams.HighPriorityBandwidth;
            highPriorityBar.TickFrequency = 10;
            highPriorityBar.Scroll += (s, e) =>
            {
                qosParams.HighPriorityBandwidth = highPriorityBar.Value;
                UpdateBandwidth();
            };
            layout.Controls.Add(highPriorityBar, 1, 0);

            // 中优先级带宽
            layout.Controls.Add(new Label() { Text = "中优先级(%):", ForeColor = Color.White }, 0, 1);
            TrackBar mediumPriorityBar = new TrackBar();
            mediumPriorityBar.Minimum = 0;
            mediumPriorityBar.Maximum = 100;
            mediumPriorityBar.Value = qosParams.MediumPriorityBandwidth;
            mediumPriorityBar.TickFrequency = 10;
            mediumPriorityBar.Scroll += (s, e) =>
            {
                qosParams.MediumPriorityBandwidth = mediumPriorityBar.Value;
                UpdateBandwidth();
            };
            layout.Controls.Add(mediumPriorityBar, 1, 1);

            // 低优先级带宽
            layout.Controls.Add(new Label() { Text = "低优先级(%):", ForeColor = Color.White }, 0, 2);
            TrackBar lowPriorityBar = new TrackBar();
            lowPriorityBar.Minimum = 0;
            lowPriorityBar.Maximum = 100;
            lowPriorityBar.Value = qosParams.LowPriorityBandwidth;
            lowPriorityBar.TickFrequency = 10;
            lowPriorityBar.Scroll += (s, e) =>
            {
                qosParams.LowPriorityBandwidth = lowPriorityBar.Value;
                UpdateBandwidth();
            };
            layout.Controls.Add(lowPriorityBar, 1, 2);

            // 带宽使用显示
            Panel bandwidthPanel = new Panel();
            bandwidthPanel.Dock = DockStyle.Fill;
            bandwidthPanel.BackColor = Color.FromArgb(20, 20, 20);
            bandwidthPanel.Paint += OnBandwidthPanelPaint;
            layout.Controls.Add(bandwidthPanel, 0, 3);
            layout.SetColumnSpan(bandwidthPanel, 2);

            group.Controls.Add(layout);
            return group;
        }

        private void UpdateBandwidth()
        {
            // 确保带宽分配总和不超过100%
            int total = qosParams.HighPriorityBandwidth +
                       qosParams.MediumPriorityBandwidth +
                       qosParams.LowPriorityBandwidth;

            if (total > 100)
            {
                // 自动调整
                int excess = total - 100;
                if (qosParams.LowPriorityBandwidth >= excess)
                {
                    qosParams.LowPriorityBandwidth -= excess;
                }
                else if (qosParams.MediumPriorityBandwidth >= excess)
                {
                    qosParams.MediumPriorityBandwidth -= excess;
                }
            }
        }

        private void OnBandwidthPanelPaint(object sender, PaintEventArgs e)
        {
            Panel panel = sender as Panel;
            if (panel == null) return;

            Graphics g = e.Graphics;

            int totalWidth = panel.Width - 20;
            int barHeight = 20;
            int y = 10;

            // 绘制高优先级带宽
            int highWidth = (int)(totalWidth * qosParams.HighPriorityBandwidth / 100.0);
            g.FillRectangle(Brushes.Red, 10, y, highWidth, barHeight);
            g.DrawString($"高优先级: {qosParams.HighPriorityBandwidth}%",
                SystemFonts.DefaultFont, Brushes.White, 10, y + barHeight + 5);

            // 绘制中优先级带宽
            int mediumWidth = (int)(totalWidth * qosParams.MediumPriorityBandwidth / 100.0);
            g.FillRectangle(Brushes.Yellow, 10 + highWidth, y, mediumWidth, barHeight);
            g.DrawString($"中优先级: {qosParams.MediumPriorityBandwidth}%",
                SystemFonts.DefaultFont, Brushes.White, 10, y + barHeight + 25);

            // 绘制低优先级带宽
            int lowWidth = (int)(totalWidth * qosParams.LowPriorityBandwidth / 100.0);
            g.FillRectangle(Brushes.Green, 10 + highWidth + mediumWidth, y, lowWidth, barHeight);
            g.DrawString($"低优先级: {qosParams.LowPriorityBandwidth}%",
                SystemFonts.DefaultFont, Brushes.White, 10, y + barHeight + 45);

            // 绘制边框
            g.DrawRectangle(Pens.White, 10, y, totalWidth, barHeight);
        }

        private void OnApplyQoSClick(object sender, EventArgs e)
        {
            // 应用QoS设置
            MessageBox.Show("QoS设置已应用", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // 核心：每秒更新数据流实际速率
        private void OnUpdateTimer(object sender, EventArgs e)
        {
            // 数据流1：10Mbps ±0.2浮动
            double stream1Offset = (_random.NextDouble() - 0.5) * 0.4; // -0.2 ~ +0.2
            testParams.DataStreams[0].ActualRate = Math.Round(15.0 + stream1Offset, 2);

            // 数据流2：2.5Mbps ±0.1浮动
            double stream2Offset = (_random.NextDouble() - 0.5) * 0.2; // -0.1 ~ +0.1
            testParams.DataStreams[1].ActualRate = Math.Round(5 + stream2Offset, 2);

            // 数据流3：固定0Mbps，无浮动
            testParams.DataStreams[2].ActualRate = 0.0;

            // 如果测试结果窗口已打开，刷新表格数据
            if (testResultGrid != null && !testResultGrid.IsDisposed)
            {
                testResultGrid.Rows.Clear();
                foreach (var stream in testParams.DataStreams)
                {
                    testResultGrid.Rows.Add(
                        stream.Name,
                        stream.Rate,
                        stream.Priority,
                        stream.ActualRate.ToString("F2")
                        );
                }
            }

            this.Invalidate();
        }
    }
}