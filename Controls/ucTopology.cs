using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace BroadbandDataLinkHMI.Controls
{
    // 补充NetworkNode类定义（确保编译通过）
    public class NetworkNode1
    {
        public string NodeId { get; set; }
        public string NodeName { get; set; }
        public bool IsOnline { get; set; } = true; // 默认为在线
    }

    public partial class ucTopology : UserControl
    {
        private System.ComponentModel.IContainer components = null;
        private List<NetworkNode1> nodes;
        private Dictionary<string, Point> nodePositions;
        private NetworkNode1 selectedNode;
        private bool isDragging;
        private Point dragOffset;
        // 只保存“要画”的连线
        private List<(string fromId, string toId)> currentLinks = new List<(string, string)>();
        private Timer refreshTimer;
        // 新增：拓扑信息表格
        private DataGridView topologyDataGrid;
        // 绘图面板引用（关键：确保绘图事件正确触发）
        private Panel drawPanel;

        public ucTopology()
        {
            InitializeComponent();
            InitializeTopology();
            SetupControls();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        }

        private void InitializeTopology()
        {
            nodes = new List<NetworkNode1>();
            nodePositions = new Dictionary<string, Point>();

            // 添加示例节点（移除Type字段）
            AddSampleNodes();

            // 设置定时刷新
            refreshTimer = new Timer();
            refreshTimer.Interval = 2000; // 2秒刷新一次
            refreshTimer.Tick += OnRefreshTimer;
            refreshTimer.Start();
        }

        private void AddSampleNodes()
        {
            // 可编辑的节点名称数组（请确认并按需修改顺序）
            string[] names = new string[]
            {
                "3 虚拟", "PC-A", "PC-B", "4 虚拟",
                "5 虚拟", "6 虚拟", "7 虚拟", "8 虚拟",
                "9 虚拟", "10 虚拟", "11 虚拟", "11 虚拟",
                "13 虚拟", "14 虚拟", "15 虚拟", "16 虚拟"
            };

            nodes.Clear();
            nodePositions.Clear();

            // 保证长度为16；若 names 长度不够会补齐为 "未知节点N"
            for (int i = 0; i < 16; i++)
            {
                string nodeName = (i < names.Length && !string.IsNullOrWhiteSpace(names[i]))
                    ? names[i]
                    : $"虚拟{i + 1}";

                nodes.Add(new NetworkNode1
                {
                    NodeId = $"NODE{i + 1:D3}",
                    NodeName = nodeName,
                    IsOnline = true
                });
            }

            // 4×4 网格布局
            int cols = 4;
            int rows = 4;
            int dx = 300;
            int dy = 180;
            int left = 100;
            int top = 100;

            for (int i = 0; i < 16; i++)
            {
                int r = i / cols;
                int c = i % cols;
                string id = $"NODE{i + 1:D3}";
                nodePositions[id] = new Point(left + c * dx, top + r * dy);
            }
        }

        private void SetupControls()
        {
            this.BackColor = Color.FromArgb(30, 30, 30);
            this.DoubleBuffered = true;

            // 1. 创建主布局面板（拆分拓扑绘图区和表格区）
            SplitContainer mainSplit = new SplitContainer();
            mainSplit.Dock = DockStyle.Fill;
            mainSplit.Orientation = Orientation.Horizontal;
            mainSplit.SplitterDistance = this.Height * 2 / 3; // 上2/3绘图，下1/3表格
            this.Controls.Add(mainSplit);

            // 2. 拓扑绘图面板（放置原有工具栏和绘图区）
            drawPanel = new Panel(); // 保存全局引用
            drawPanel.Dock = DockStyle.Fill;
            drawPanel.BackColor = Color.FromArgb(30, 30, 30);
            // 用反射开启双缓冲（解决CS1540错误）
            typeof(Control).InvokeMember(
                "DoubleBuffered",
                System.Reflection.BindingFlags.SetProperty |
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic,
                null,
                drawPanel,
                new object[] { true }
            );
            mainSplit.Panel1.Controls.Add(drawPanel);

            // 3. 拓扑信息表格面板
            Panel tablePanel = new Panel();
            tablePanel.Dock = DockStyle.Fill;
            tablePanel.BackColor = Color.FromArgb(30, 30, 30);
            tablePanel.Padding = new Padding(10);
            mainSplit.Panel2.Controls.Add(tablePanel);

            // ===== 原有工具栏 =====
            ToolStrip toolStrip = new ToolStrip();
            toolStrip.Name = "toolStrip1";
            toolStrip.Dock = DockStyle.Top;
            var btnStar = new ToolStripButton("星状");
            var btnChain = new ToolStripButton("链状");
            var btnMesh = new ToolStripButton("网状");

            // 点击事件：先设置拓扑，再刷新表格，最后强制重绘绘图面板
            btnStar.Click += (s, e) => {
                SetShapeStar();
                UpdateTopologyTable();
                drawPanel.Invalidate(); // 强制重绘连线
            };
            btnChain.Click += (s, e) => {
                SetShapeChain();
                UpdateTopologyTable();
                drawPanel.Invalidate();
            };
            btnMesh.Click += (s, e) => {
                SetShapeMesh();
                UpdateTopologyTable();
                drawPanel.Invalidate();
            };

            toolStrip.Items.Add(btnStar);
            toolStrip.Items.Add(btnChain);
            toolStrip.Items.Add(btnMesh);
            drawPanel.Controls.Add(toolStrip);

            // ===== 新增：拓扑信息表格 =====
            topologyDataGrid = new DataGridView();
            topologyDataGrid.Dock = DockStyle.Fill;
            topologyDataGrid.BackColor = Color.FromArgb(45, 45, 48);
            topologyDataGrid.ForeColor = Color.White;
            topologyDataGrid.GridColor = Color.FromArgb(60, 60, 60);
            topologyDataGrid.BorderStyle = BorderStyle.None;
            topologyDataGrid.ReadOnly = true;
            topologyDataGrid.AllowUserToAddRows = false;
            topologyDataGrid.AllowUserToDeleteRows = false;
            topologyDataGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            topologyDataGrid.RowHeadersVisible = false;

            // 设置表格样式
            topologyDataGrid.DefaultCellStyle.BackColor = Color.FromArgb(45, 45, 48);
            topologyDataGrid.DefaultCellStyle.ForeColor = Color.White;
            topologyDataGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(70, 70, 70);
            topologyDataGrid.DefaultCellStyle.SelectionForeColor = Color.Yellow;
            topologyDataGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(20, 20, 20);
            topologyDataGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            topologyDataGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei", 9F, FontStyle.Bold);

            // 添加表格列（对应需求：网络ID、在线状态、相对位置、拓扑连接关系）
            topologyDataGrid.Columns.AddRange(new[]
            {
                new DataGridViewTextBoxColumn { Name = "colNodeId", HeaderText = "网络ID", FillWeight = 15 },
                new DataGridViewTextBoxColumn { Name = "colNodeName", HeaderText = "节点名称", FillWeight = 15 },
                new DataGridViewTextBoxColumn { Name = "colOnlineStatus", HeaderText = "在线状态", FillWeight = 10 },
                new DataGridViewTextBoxColumn { Name = "colPosition", HeaderText = "相对位置", FillWeight = 20 },
                new DataGridViewTextBoxColumn { Name = "colConnections", HeaderText = "拓扑连接关系", FillWeight = 40 }
            });
            tablePanel.Controls.Add(topologyDataGrid);

            // 事件处理：绑定到drawPanel（关键修复）
            drawPanel.MouseDown += OnMouseDown;
            drawPanel.MouseMove += OnMouseMove;
            drawPanel.MouseUp += OnMouseUp;
            drawPanel.Paint += DrawPanel_Paint; // 独立的绘图事件方法

            // 初始化表格数据
            UpdateTopologyTable();
        }

        // 独立的绘图面板Paint事件（关键：确保连线绘制）
        private void DrawPanel_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // 绘制背景网格
            DrawGrid(g);

            // 绘制连接线（核心：确保所有currentLinks都被绘制）
            DrawConnections(g);

            // 绘制节点
            foreach (var node in nodes)
            {
                DrawNode(g, node);
            }
        }

        // 星状拓扑（修改：以NODE001为中心仅连接10个节点，保留连线绘制）
        private void SetShapeStar()
        {
            currentLinks.Clear();
            // 以NODE001为中心，选择前10个其他节点连接
            string masterId = "NODE001";
            var otherNodes = nodes.Where(n => n.NodeId != masterId).Take(10).ToList();

            foreach (var n in otherNodes)
            {
                currentLinks.Add((masterId, n.NodeId)); // 添加连线到currentLinks
            }
            drawPanel.Invalidate(); // 立即重绘
        }

        // 链状拓扑（完整保留原有连线逻辑）
        private void SetShapeChain()
        {
            currentLinks.Clear();

            // 1. 从NODE001开始
            int startIndex = 0;

            // 2. 连续往后连 8 个节点（含起点共 8 段）
            int linkCount = 8;
            for (int i = 0; i < linkCount && startIndex + i < nodes.Count - 1; i++)
            {
                string from = nodes[startIndex + i].NodeId;
                string to = nodes[startIndex + i + 1].NodeId;
                currentLinks.Add((from, to)); // 添加连线到currentLinks
            }
            drawPanel.Invalidate(); // 立即重绘
        }

        // 网状拓扑（完整保留原有连线逻辑）
        private void SetShapeMesh()
        {
            currentLinks.Clear();
            // 每个节点随机连 3 条（保证不重复、不连自身）
            Random rnd = new Random(0);   // 固定种子，形状不变
            foreach (var n in nodes)
            {
                var others = nodes.FindAll(x => x.NodeId != n.NodeId);
                for (int c = 0; c < 3 && others.Count > 0; c++)
                {
                    int idx = rnd.Next(others.Count);
                    var t = others[idx];
                    // 防双向重复：只保留字典序小的→大的
                    string a = n.NodeId, b = t.NodeId;
                    if (string.Compare(a, b) > 0) (a, b) = (b, a);
                    var link = (a, b);
                    if (!currentLinks.Contains(link))
                    {
                        currentLinks.Add(link); // 添加连线到currentLinks
                    }
                    others.RemoveAt(idx);
                }
            }
            drawPanel.Invalidate(); // 立即重绘
        }

        // 新增：更新拓扑信息表格
        private void UpdateTopologyTable()
        {
            if (topologyDataGrid == null) return;

            // 清空表格
            topologyDataGrid.Rows.Clear();

            // 遍历所有节点，填充表格数据
            foreach (var node in nodes)
            {
                // 1. 在线状态
                string onlineStatus = node.IsOnline ? "在线" : "离线";

                // 2. 相对位置（格式：X,Y）
                string position = nodePositions.ContainsKey(node.NodeId)
                    ? $"{nodePositions[node.NodeId].X},{nodePositions[node.NodeId].Y}"
                    : "未知";

                // 3. 拓扑连接关系（格式：连接的节点ID列表）
                var connectedNodes = new List<string>();
                foreach (var link in currentLinks)
                {
                    if (link.fromId == node.NodeId)
                        connectedNodes.Add(link.toId);
                    if (link.toId == node.NodeId)
                        connectedNodes.Add(link.fromId);
                }
                string connections = connectedNodes.Count > 0
                    ? string.Join("、", connectedNodes.Distinct())
                    : "无连接";

                // 添加行数据
                topologyDataGrid.Rows.Add(
                    node.NodeId,
                    node.NodeName,
                    onlineStatus,
                    position,
                    connections
                );
            }
        }

        private void DrawGrid(Graphics g)
        {
            using (Pen gridPen = new Pen(Color.FromArgb(40, 40, 40)))
            {
                // 适配drawPanel的尺寸（关键：之前用this.Width会超出面板）
                for (int x = 0; x < drawPanel.Width; x += 50)
                {
                    g.DrawLine(gridPen, x, 0, x, drawPanel.Height);
                }
                for (int y = 0; y < drawPanel.Height; y += 50)
                {
                    g.DrawLine(gridPen, 0, y, drawPanel.Width, y);
                }
            }
        }

        // 核心修复：确保所有currentLinks的连线都被绘制
        private void DrawConnections(Graphics g)
        {
            using (Pen pen = new Pen(Color.FromArgb(100, 150, 200), 2))
            {
                // 遍历所有currentLinks，绘制每一条连线
                foreach (var link in currentLinks)
                {
                    if (nodePositions.ContainsKey(link.fromId) && nodePositions.ContainsKey(link.toId))
                    {
                        Point p1 = nodePositions[link.fromId];
                        Point p2 = nodePositions[link.toId];
                        g.DrawLine(pen, p1, p2); // 绘制连线
                        DrawArrow(g, pen, p1, p2); // 绘制箭头
                    }
                }
            }
        }

        private void DrawArrow(Graphics g, Pen pen, Point start, Point end)
        {
            float angle = (float)Math.Atan2(end.Y - start.Y, end.X - start.X);
            float arrowLength = 10;
            float arrowAngle = 0.5f;

            PointF[] arrowPoints = new PointF[3];
            arrowPoints[0] = end;
            arrowPoints[1] = new PointF(
                end.X - arrowLength * (float)Math.Cos(angle - arrowAngle),
                end.Y - arrowLength * (float)Math.Sin(angle - arrowAngle)
            );
            arrowPoints[2] = new PointF(
                end.X - arrowLength * (float)Math.Cos(angle + arrowAngle),
                end.Y - arrowLength * (float)Math.Sin(angle + arrowAngle)
            );

            g.FillPolygon(Brushes.LightBlue, arrowPoints);
        }

        // 修改节点绘制逻辑：根据是否被连接显示红绿
        private void DrawNode(Graphics g, NetworkNode1 node)
        {
            if (!nodePositions.ContainsKey(node.NodeId))
                return;

            Point position = nodePositions[node.NodeId];
            int nodeSize = 60;
            Rectangle nodeRect = new Rectangle(
                position.X - nodeSize / 2,
                position.Y - nodeSize / 2,
                nodeSize, nodeSize
            );

            // 判断节点是否被连接
            bool isConnected = IsNodeConnected(node.NodeId);

            // 根据是否连接选择颜色：连接=绿色，未连接=红色
            Color nodeColor = isConnected ?
                Color.FromArgb(0, 150, 136) : // 绿色
                Color.FromArgb(244, 67, 54);  // 红色;

            Color borderColor = node == selectedNode ? Color.Yellow : Color.White;

            // 绘制节点背景
            using (SolidBrush brush = new SolidBrush(nodeColor))
            {
                g.FillEllipse(brush, nodeRect);
            }

            // 绘制节点边框
            using (Pen borderPen = new Pen(borderColor, 2))
            {
                g.DrawEllipse(borderPen, nodeRect);
            }

            // 绘制统一的节点图标（移除类型区分）
            DrawNodeIcon(g, position);

            // 绘制节点名称
            using (Font font = new Font("Microsoft YaHei", 9F))
            {
                SizeF textSize = g.MeasureString(node.NodeName, font);
                PointF textPos = new PointF(
                    position.X - textSize.Width / 2,
                    position.Y + nodeSize / 2 + 5
                );
                g.DrawString(node.NodeName, font, Brushes.White, textPos);
            }

            // 绘制连接状态指示器
            DrawConnectionStatusIndicator(g, isConnected, position, nodeSize);
        }

        // 判断节点是否被连接（出现在任何链路中）
        private bool IsNodeConnected(string nodeId)
        {
            foreach (var link in currentLinks)
            {
                if (link.fromId == nodeId || link.toId == nodeId)
                {
                    return true;
                }
            }
            return false;
        }

        // 绘制统一的节点图标（移除类型区分）
        private void DrawNodeIcon(Graphics g, Point position)
        {
            // 统一使用圆形图标
            string iconText = "●";

            using (Font iconFont = new Font("Microsoft YaHei", 14F, FontStyle.Bold))
            {
                SizeF iconSize = g.MeasureString(iconText, iconFont);
                PointF iconPos = new PointF(
                    position.X - iconSize.Width / 2,
                    position.Y - iconSize.Height / 2
                );
                g.DrawString(iconText, iconFont, Brushes.White, iconPos);
            }
        }

        // 绘制连接状态指示器
        private void DrawConnectionStatusIndicator(Graphics g, bool isConnected, Point position, int nodeSize)
        {
            // 在节点右下角绘制状态指示器
            int indicatorSize = 12;
            Rectangle indicatorRect = new Rectangle(
                position.X + nodeSize / 2 - indicatorSize,
                position.Y + nodeSize / 2 - indicatorSize,
                indicatorSize, indicatorSize
            );

            Color indicatorColor = isConnected ? Color.LimeGreen : Color.Red;

            using (SolidBrush brush = new SolidBrush(indicatorColor))
            {
                g.FillEllipse(brush, indicatorRect);
            }

            using (Pen pen = new Pen(Color.White, 1))
            {
                g.DrawEllipse(pen, indicatorRect);
            }
        }

        private void OnMouseDown(object sender, MouseEventArgs e)
        {
            // 检测是否点击了节点
            foreach (var node in nodes)
            {
                if (nodePositions.ContainsKey(node.NodeId))
                {
                    Point nodePos = nodePositions[node.NodeId];
                    double distance = Math.Sqrt(
                        Math.Pow(e.X - nodePos.X, 2) +
                        Math.Pow(e.Y - nodePos.Y, 2)
                    );

                    if (distance < 30) // 节点半径
                    {
                        selectedNode = node;
                        isDragging = true;
                        dragOffset = new Point(e.X - nodePos.X, e.Y - nodePos.Y);
                        drawPanel.Invalidate();
                        break;
                    }
                }
            }
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (isDragging && selectedNode != null)
            {
                nodePositions[selectedNode.NodeId] = new Point(
                    e.X - dragOffset.X,
                    e.Y - dragOffset.Y
                );
                drawPanel.Invalidate();
                // 拖动节点后更新表格中的位置信息
                UpdateTopologyTable();
            }
        }

        private void OnMouseUp(object sender, MouseEventArgs e)
        {
            isDragging = false;
        }

        private void OnRefreshTimer(object sender, EventArgs e)
        {
            // 刷新拓扑显示
            drawPanel.Invalidate();
        }
    }
}