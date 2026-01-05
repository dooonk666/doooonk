using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using BroadbandDataLinkHMI.Models;

namespace BroadbandDataLinkHMI.Controls
{
    public partial class ucTopology : UserControl
    {
        private List<NetworkNode> nodes;
        private Dictionary<string, Point> nodePositions;
        private NetworkNode selectedNode;
        private bool isDragging;
        private Point dragOffset;
        
        private Timer refreshTimer;

        public ucTopology()
        {
            InitializeComponent();
            InitializeTopology();
            SetupControls();
        }

        private void InitializeTopology()
        {
            nodes = new List<NetworkNode>();
            nodePositions = new Dictionary<string, Point>();
            
            // 添加示例节点
            AddSampleNodes();
            
            // 设置定时刷新
            refreshTimer = new Timer();
            refreshTimer.Interval = 2000; // 2秒刷新一次
            refreshTimer.Tick += OnRefreshTimer;
            refreshTimer.Start();
        }

        private void AddSampleNodes()
        {
            nodes.Add(new NetworkNode 
            { 
                NodeId = "NODE001", 
                NodeName = "主节点1", 
                Type = NodeType.Master,
                Status = NodeStatus.Online 
            });
            nodes.Add(new NetworkNode 
            { 
                NodeId = "NODE002", 
                NodeName = "从节点1", 
                Type = NodeType.Slave,
                Status = NodeStatus.Online 
            });
            nodes.Add(new NetworkNode 
            { 
                NodeId = "NODE003", 
                NodeName = "从节点2", 
                Type = NodeType.Slave,
                Status = NodeStatus.Offline 
            });
            nodes.Add(new NetworkNode 
            { 
                NodeId = "NODE004", 
                NodeName = "中继节点1", 
                Type = NodeType.Relay,
                Status = NodeStatus.Online 
            });
            
            // 设置节点位置
            nodePositions["NODE001"] = new Point(400, 300);
            nodePositions["NODE002"] = new Point(200, 200);
            nodePositions["NODE003"] = new Point(600, 200);
            nodePositions["NODE004"] = new Point(400, 150);
        }

        private void SetupControls()
        {
            this.BackColor = Color.FromArgb(30, 30, 30);
            this.DoubleBuffered = true;
            
            // 添加工具栏
            ToolStrip toolStrip = new ToolStrip();
            toolStrip.Items.Add("刷新", null, (s, e) => RefreshTopology());
            toolStrip.Items.Add("居中显示", null, (s, e) => CenterTopology());
            toolStrip.Items.Add("放大", null, (s, e) => ZoomIn());
            toolStrip.Items.Add("缩小", null, (s, e) => ZoomOut());
            toolStrip.Items.Add("添加节点", null, OnAddNode);
            toolStrip.Items.Add("删除节点", null, OnDeleteNode);
            
            toolStrip.Dock = DockStyle.Top;
            this.Controls.Add(toolStrip);
            
            // 添加节点信息面板
            Panel infoPanel = new Panel();
            infoPanel.Width = 250;
            infoPanel.Dock = DockStyle.Right;
            infoPanel.BackColor = Color.FromArgb(45, 45, 48);
            infoPanel.Padding = new Padding(10);
            
            CreateNodeInfoPanel(infoPanel);
            this.Controls.Add(infoPanel);
            
            // 事件处理
            this.MouseDown += OnMouseDown;
            this.MouseMove += OnMouseMove;
            this.MouseUp += OnMouseUp;
            this.Paint += OnPaint;
        }

        private void CreateNodeInfoPanel(Panel panel)
        {
            Label lblTitle = new Label();
            lblTitle.Text = "节点信息";
            lblTitle.ForeColor = Color.White;
            lblTitle.Font = new Font("Microsoft YaHei", 12F, FontStyle.Bold);
            lblTitle.Dock = DockStyle.Top;
            lblTitle.Height = 30;
            panel.Controls.Add(lblTitle);
            
            // 节点列表
            ListBox lstNodes = new ListBox();
            lstNodes.Dock = DockStyle.Top;
            lstNodes.Height = 150;
            lstNodes.BackColor = Color.FromArgb(30, 30, 30);
            lstNodes.ForeColor = Color.White;
            lstNodes.SelectionMode = SelectionMode.MultiSimple;
            
            foreach (var node in nodes)
            {
                lstNodes.Items.Add($"{node.NodeName} ({node.NodeId})");
            }
            
            panel.Controls.Add(lstNodes);
            
            // 节点详情
            Panel detailPanel = new Panel();
            detailPanel.Dock = DockStyle.Fill;
            detailPanel.BackColor = Color.FromArgb(30, 30, 30);
            detailPanel.Padding = new Padding(5);
            
            CreateNodeDetailPanel(detailPanel);
            panel.Controls.Add(detailPanel);
        }

        private void CreateNodeDetailPanel(Panel panel)
        {
            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Fill;
            table.ColumnCount = 2;
            table.RowCount = 6;
            
            string[] labels = { "节点ID", "节点名称", "节点类型", "在线状态", "信号强度", "传输速率" };
            
            for (int i = 0; i < labels.Length; i++)
            {
                Label lbl = new Label();
                lbl.Text = labels[i] + ":";
                lbl.ForeColor = Color.LightGray;
                lbl.AutoSize = true;
                table.Controls.Add(lbl, 0, i);
                
                TextBox txt = new TextBox();
                txt.ReadOnly = true;
                txt.BackColor = Color.FromArgb(30, 30, 30);
                txt.ForeColor = Color.White;
                txt.BorderStyle = BorderStyle.None;
                txt.Dock = DockStyle.Fill;
                table.Controls.Add(txt, 1, i);
            }
            
            panel.Controls.Add(table);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            
            // 绘制背景网格
            DrawGrid(g);
            
            // 绘制连接线
            DrawConnections(g);
            
            // 绘制节点
            foreach (var node in nodes)
            {
                DrawNode(g, node);
            }
        }

        private void DrawGrid(Graphics g)
        {
            using (Pen gridPen = new Pen(Color.FromArgb(40, 40, 40)))
            {
                for (int x = 0; x < this.Width; x += 50)
                {
                    g.DrawLine(gridPen, x, 0, x, this.Height);
                }
                for (int y = 0; y < this.Height; y += 50)
                {
                    g.DrawLine(gridPen, 0, y, this.Width, y);
                }
            }
        }

        private void DrawConnections(Graphics g)
        {
            using (Pen connectionPen = new Pen(Color.FromArgb(100, 150, 200), 2))
            {
                // 绘制主节点到从节点的连接
                var masterNode = nodes.Find(n => n.Type == NodeType.Master);
                if (masterNode != null)
                {
                    Point masterPos = nodePositions[masterNode.NodeId];
                    
                    foreach (var node in nodes)
                    {
                        if (node != masterNode && node.Status == NodeStatus.Online)
                        {
                            Point nodePos = nodePositions[node.NodeId];
                            g.DrawLine(connectionPen, masterPos, nodePos);
                            
                            // 绘制箭头
                            DrawArrow(g, connectionPen, masterPos, nodePos);
                        }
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

        private void DrawNode(Graphics g, NetworkNode node)
        {
            if (!nodePositions.ContainsKey(node.NodeId))
                return;
                
            Point position = nodePositions[node.NodeId];
            int nodeSize = 60;
            Rectangle nodeRect = new Rectangle(
                position.X - nodeSize/2, 
                position.Y - nodeSize/2, 
                nodeSize, nodeSize
            );
            
            // 根据节点状态选择颜色
            Color nodeColor = GetNodeColor(node.Status);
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
            
            // 绘制节点图标
            DrawNodeIcon(g, node, position);
            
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
            
            // 绘制状态指示器
            DrawStatusIndicator(g, node, position, nodeSize);
        }

        private Color GetNodeColor(NodeStatus status)
        {
            switch (status)
            {
                case NodeStatus.Online:
                    return Color.FromArgb(0, 150, 136); // 绿色
                case NodeStatus.Offline:
                    return Color.FromArgb(244, 67, 54); // 红色
                case NodeStatus.Error:
                    return Color.FromArgb(255, 152, 0); // 橙色
                default:
                    return Color.FromArgb(158, 158, 158); // 灰色
            }
        }

        private void DrawNodeIcon(Graphics g, NetworkNode node, Point position)
        {
            // 根据节点类型绘制不同图标
            string iconText = "";
            switch (node.Type)
            {
                case NodeType.Master:
                    iconText = "★";
                    break;
                case NodeType.Slave:
                    iconText = "●";
                    break;
                case NodeType.Relay:
                    iconText = "◆";
                    break;
            }
            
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

        private void DrawStatusIndicator(Graphics g, NetworkNode node, Point position, int nodeSize)
        {
            // 在节点右下角绘制状态指示器
            int indicatorSize = 12;
            Rectangle indicatorRect = new Rectangle(
                position.X + nodeSize/2 - indicatorSize,
                position.Y + nodeSize/2 - indicatorSize,
                indicatorSize, indicatorSize
            );
            
            Color indicatorColor = node.Status == NodeStatus.Online ? 
                Color.LimeGreen : Color.Red;
                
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
                        this.Invalidate();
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
                this.Invalidate();
            }
        }

        private void OnMouseUp(object sender, MouseEventArgs e)
        {
            isDragging = false;
        }

        private void OnRefreshTimer(object sender, EventArgs e)
        {
            // 模拟节点状态变化
            Random rand = new Random();
            foreach (var node in nodes)
            {
                if (rand.Next(100) < 5) // 5%概率状态变化
                {
                    node.Status = node.Status == NodeStatus.Online ? 
                        NodeStatus.Offline : NodeStatus.Online;
                }
            }
            
            this.Invalidate();
        }

        private void RefreshTopology()
        {
            // 刷新拓扑信息
            this.Invalidate();
        }

        private void CenterTopology()
        {
            // 将拓扑图居中显示
            this.Invalidate();
        }

        private void ZoomIn()
        {
            // 放大拓扑图
            this.Invalidate();
        }

        private void ZoomOut()
        {
            // 缩小拓扑图
            this.Invalidate();
        }

        private void OnAddNode(object sender, EventArgs e)
        {
            // 添加新节点
            using (Form addNodeForm = new Form())
            {
                addNodeForm.Text = "添加节点";
                addNodeForm.Size = new Size(300, 200);
                addNodeForm.StartPosition = FormStartPosition.CenterParent;
                
                // 添加控件和逻辑...
                
                if (addNodeForm.ShowDialog() == DialogResult.OK)
                {
                    // 添加节点逻辑
                    this.Invalidate();
                }
            }
        }

        private void OnDeleteNode(object sender, EventArgs e)
        {
            // 删除选中节点
            if (selectedNode != null)
            {
                nodes.Remove(selectedNode);
                nodePositions.Remove(selectedNode.NodeId);
                selectedNode = null;
                this.Invalidate();
            }
        }
    }
}