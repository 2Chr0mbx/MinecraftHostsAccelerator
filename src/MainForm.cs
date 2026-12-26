using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace MinecraftHostsAccelerator
{
    internal sealed class BufferedListView : ListView
    {
        public BufferedListView()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }

    public sealed class MainForm : Form
    {
        private static readonly Color WindowBack = Color.FromArgb(246, 247, 249);
        private static readonly Color Surface = Color.White;
        private static readonly Color TextMain = Color.FromArgb(31, 41, 55);
        private static readonly Color TextMuted = Color.FromArgb(96, 106, 118);
        private static readonly Color Accent = Color.FromArgb(0, 95, 184);
        private static readonly Color AccentHover = Color.FromArgb(0, 112, 210);
        private static readonly Color AccentPressed = Color.FromArgb(0, 78, 153);
        private static readonly Color ButtonBorder = Color.FromArgb(188, 198, 210);
        private static readonly Color ButtonHover = Color.FromArgb(232, 241, 252);
        private static readonly Color ButtonPressed = Color.FromArgb(213, 230, 249);

        private static readonly Color FastGreen = Color.FromArgb(15, 123, 58);
        private static readonly Color MediumOrange = Color.FromArgb(180, 92, 0);
        private static readonly Color SlowRed = Color.FromArgb(196, 48, 48);
        private static readonly Color TimeoutGray = Color.FromArgb(105, 114, 125);

        private readonly AppOptions _options;
        private readonly bool _isAdministrator;
        private readonly ToolTip _toolTip;

        private readonly Font _baseFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        private readonly Font _titleFont = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold, GraphicsUnit.Point);
        private readonly Font _sectionFont = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold, GraphicsUnit.Point);
        private readonly Font _noteFont = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
        private readonly Font _buttonFont = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
        private readonly Font _primaryButtonFont = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold, GraphicsUnit.Point);
        private readonly Font _bestIpFont = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold, GraphicsUnit.Point);
        private readonly Font _bestLatencyFont = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold, GraphicsUnit.Point);
        private readonly Font _monoFont = new Font("Consolas", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
        private readonly Font _monoBoldFont = new Font("Consolas", 9.5F, FontStyle.Bold, GraphicsUnit.Point);

        private BufferedListView _listView;
        private Label _summaryLabel;
        private Label _bestIpLabel;
        private Label _bestLatencyLabel;
        private Label _lastTestLabel;
        private Label _adminLabel;
        private Button _applyButton;
        private Button _retestButton;
        private Button _rollbackButton;
        private Button _openHostsButton;
        private Button _exitButton;

        private List<LatencyResult> _latestSorted;
        private LatencyResult _latestBest;
        private bool _isMeasuring;
        private bool _closing;
        private int _measurementGeneration;
        private Stopwatch _measureWatch;

        public MainForm(AppOptions options)
        {
            if (options == null) throw new ArgumentNullException("options");
            _options = options;
            _isAdministrator = Program.IsAdministrator();
            _toolTip = new ToolTip();
            _toolTip.AutoPopDelay = 15000;
            _toolTip.InitialDelay = 500;
            _toolTip.ReshowDelay = 100;

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Minecraft Hosts Accelerator";
            Font = _baseFont;
            ForeColor = TextMain;
            BackColor = WindowBack;
            ClientSize = new Size(1000, 690);
            MinimumSize = new Size(880, 590);
            StartPosition = FormStartPosition.CenterScreen;
            Icon = SystemIcons.Shield;
            KeyPreview = true;
            DoubleBuffered = true;

            BuildUi();
            PopulatePendingRows("测速中…", "等待结果");

            _applyButton.Enabled = false;
            _retestButton.Enabled = false;
            ActiveControl = _listView;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            AdjustColumnWidths();
            StartMeasurement();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _closing = true;
            _measurementGeneration++;
            base.OnFormClosing(e);
        }

        private void BuildUi()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.BackColor = WindowBack;
            root.Padding = new Padding(20, 14, 20, 16);
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            Controls.Add(root);

            root.Controls.Add(BuildHeader(), 0, 0);

            TableLayoutPanel body = new TableLayoutPanel();
            body.Dock = DockStyle.Fill;
            body.BackColor = WindowBack;
            body.Margin = new Padding(0);
            body.Padding = new Padding(0);
            body.ColumnCount = 2;
            body.RowCount = 1;
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 268F));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.Controls.Add(body, 0, 1);

            body.Controls.Add(BuildListPanel(), 0, 0);
            body.Controls.Add(BuildActionPanel(), 1, 0);
        }

        private Control BuildHeader()
        {
            TableLayoutPanel header = new TableLayoutPanel();
            header.Dock = DockStyle.Fill;
            header.AutoSize = true;
            header.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            header.BackColor = WindowBack;
            header.Margin = new Padding(0, 0, 0, 10);
            header.Padding = new Padding(0);
            header.ColumnCount = 1;
            header.RowCount = 1;
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            header.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            Label title = new Label();
            title.AutoSize = true;
            title.Text = "Minecraft Hosts Accelerator";
            title.Font = _titleFont;
            title.ForeColor = TextMain;
            title.Margin = new Padding(0, 0, 0, 2);
            title.UseMnemonic = false;
            header.Controls.Add(title, 0, 0);

            return header;
        }

        private Control BuildListPanel()
        {
            GroupBox group = new GroupBox();
            group.Text = "候选 IP 与延迟";
            group.Font = _sectionFont;
            group.ForeColor = TextMain;
            group.BackColor = Surface;
            group.Dock = DockStyle.Fill;
            group.Margin = new Padding(0, 0, 12, 0);
            group.Padding = new Padding(10, 8, 10, 10);

            TableLayoutPanel content = new TableLayoutPanel();
            content.Dock = DockStyle.Fill;
            content.BackColor = Surface;
            content.Font = _baseFont;
            content.Margin = new Padding(0);
            content.Padding = new Padding(0);
            content.ColumnCount = 1;
            content.RowCount = 3;
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            group.Controls.Add(content);

            _summaryLabel = new Label();
            _summaryLabel.AutoSize = false;
            _summaryLabel.Dock = DockStyle.Fill;
            _summaryLabel.Height = 28;
            _summaryLabel.MinimumSize = new Size(0, 28);
            _summaryLabel.TextAlign = ContentAlignment.MiddleLeft;
            _summaryLabel.Font = _baseFont;
            _summaryLabel.ForeColor = TextMain;
            _summaryLabel.AutoEllipsis = true;
            _summaryLabel.UseMnemonic = false;
            _summaryLabel.Margin = new Padding(0, 0, 0, 5);
            _summaryLabel.Text = "准备测速…";
            content.Controls.Add(_summaryLabel, 0, 0);

            _listView = new BufferedListView();
            _listView.Dock = DockStyle.Fill;
            _listView.Margin = new Padding(0);
            _listView.View = View.Details;
            _listView.FullRowSelect = true;
            _listView.MultiSelect = false;
            _listView.HideSelection = false;
            _listView.ShowItemToolTips = true;
            _listView.ShowGroups = false;
            _listView.GridLines = true;
            _listView.BorderStyle = BorderStyle.FixedSingle;
            _listView.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            _listView.BackColor = Color.White;
            _listView.ForeColor = TextMain;
            _listView.Font = _baseFont;
            _listView.UseCompatibleStateImageBehavior = false;
            _listView.AccessibleName = "候选 IP 延迟列表";
            _listView.AccessibleDescription = "按延迟从低到高列出 90 个候选 IP，延迟以颜色区分";
            _listView.Columns.Add("排名", 58, HorizontalAlignment.Left);
            _listView.Columns.Add("候选 IP 地址", 280, HorizontalAlignment.Left);
            _listView.Columns.Add("延迟", 90, HorizontalAlignment.Right);
            _listView.Columns.Add("状态", 130, HorizontalAlignment.Left);
            _listView.ClientSizeChanged += delegate { AdjustColumnWidths(); };
            _listView.TabStop = true;
            content.Controls.Add(_listView, 0, 1);

            FlowLayoutPanel legend = new FlowLayoutPanel();
            legend.AutoSize = true;
            legend.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            legend.WrapContents = false;
            legend.FlowDirection = FlowDirection.LeftToRight;
            legend.BackColor = Surface;
            legend.Margin = new Padding(0, 7, 0, 2);
            legend.Padding = new Padding(0);
            legend.Font = _noteFont;
            legend.Controls.Add(MakeLegend("●  ≤ 80 ms", FastGreen));
            legend.Controls.Add(MakeLegend("●  81–120 ms", MediumOrange));
            legend.Controls.Add(MakeLegend("●  > 120 ms", SlowRed));
            legend.Controls.Add(MakeLegend("●  超时/失败", TimeoutGray));
            content.Controls.Add(legend, 0, 2);

            return group;
        }

        private Label MakeLegend(string text, Color color)
        {
            Label label = new Label();
            label.AutoSize = true;
            label.Text = text;
            label.ForeColor = color;
            label.Font = _noteFont;
            label.Margin = new Padding(0, 0, 16, 0);
            label.UseMnemonic = false;
            return label;
        }

        private Control BuildActionPanel()
        {
            GroupBox group = new GroupBox();
            group.Text = "操作";
            group.Font = _sectionFont;
            group.ForeColor = TextMain;
            group.BackColor = Surface;
            group.Dock = DockStyle.Fill;
            group.Margin = new Padding(0);
            group.Padding = new Padding(12, 10, 12, 10);

            TableLayoutPanel stack = new TableLayoutPanel();
            stack.Dock = DockStyle.Fill;
            stack.BackColor = Surface;
            stack.Font = _baseFont;
            stack.Margin = new Padding(0);
            stack.Padding = new Padding(0);
            stack.ColumnCount = 1;
            stack.RowCount = 11;
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (int i = 0; i < 9; i++) stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            group.Controls.Add(stack);

            Label caption = new Label();
            caption.AutoSize = true;
            caption.Text = "最新测速的最低延迟";
            caption.Font = _noteFont;
            caption.ForeColor = TextMuted;
            caption.Margin = new Padding(0, 0, 0, 3);
            caption.UseMnemonic = false;
            stack.Controls.Add(caption, 0, 0);

            _bestIpLabel = new Label();
            _bestIpLabel.AutoSize = false;
            _bestIpLabel.Dock = DockStyle.Fill;
            _bestIpLabel.Height = 32;
            _bestIpLabel.MinimumSize = new Size(0, 32);
            _bestIpLabel.Font = _bestIpFont;
            _bestIpLabel.ForeColor = TextMain;
            _bestIpLabel.AutoEllipsis = true;
            _bestIpLabel.TextAlign = ContentAlignment.MiddleLeft;
            _bestIpLabel.UseMnemonic = false;
            _bestIpLabel.Margin = new Padding(0, 0, 0, 1);
            _bestIpLabel.Text = "等待测速";
            stack.Controls.Add(_bestIpLabel, 0, 1);

            _bestLatencyLabel = new Label();
            _bestLatencyLabel.AutoSize = false;
            _bestLatencyLabel.Dock = DockStyle.Fill;
            _bestLatencyLabel.Height = 25;
            _bestLatencyLabel.MinimumSize = new Size(0, 25);
            _bestLatencyLabel.Font = _bestLatencyFont;
            _bestLatencyLabel.ForeColor = FastGreen;
            _bestLatencyLabel.AutoEllipsis = true;
            _bestLatencyLabel.TextAlign = ContentAlignment.MiddleLeft;
            _bestLatencyLabel.UseMnemonic = false;
            _bestLatencyLabel.Margin = new Padding(0, 0, 0, 2);
            _bestLatencyLabel.Text = "";
            stack.Controls.Add(_bestLatencyLabel, 0, 2);

            _lastTestLabel = new Label();
            _lastTestLabel.AutoSize = false;
            _lastTestLabel.Dock = DockStyle.Fill;
            _lastTestLabel.Height = 21;
            _lastTestLabel.MinimumSize = new Size(0, 21);
            _lastTestLabel.Font = _noteFont;
            _lastTestLabel.ForeColor = TextMuted;
            _lastTestLabel.AutoEllipsis = true;
            _lastTestLabel.TextAlign = ContentAlignment.MiddleLeft;
            _lastTestLabel.UseMnemonic = false;
            _lastTestLabel.Margin = new Padding(0, 0, 0, 12);
            _lastTestLabel.Text = "尚未测速";
            stack.Controls.Add(_lastTestLabel, 0, 3);

            _applyButton = MakeActionButton("应用最低延迟 IP", true, 48, 10);
            _retestButton = MakeActionButton("重新测速", false, 40, 7);
            _rollbackButton = MakeActionButton("回滚 hosts 更改", false, 40, 7);
            _openHostsButton = MakeActionButton("打开本机 hosts 文件", false, 40, 7);
            _exitButton = MakeActionButton("退出程序", false, 40, 0);

            _applyButton.Click += OnApplyClicked;
            _retestButton.Click += OnRetestClicked;
            _rollbackButton.Click += OnRollbackClicked;
            _openHostsButton.Click += OnOpenHostsClicked;
            _exitButton.Click += OnExitClicked;

            stack.Controls.Add(_applyButton, 0, 4);
            stack.Controls.Add(_retestButton, 0, 5);
            stack.Controls.Add(_rollbackButton, 0, 6);
            stack.Controls.Add(_openHostsButton, 0, 7);
            stack.Controls.Add(_exitButton, 0, 8);

            _toolTip.SetToolTip(_applyButton, "将最新一次测速的最低延迟 IP 写入 hosts（会先备份；仅写入 #MC_ACCEL 标记）");
            _toolTip.SetToolTip(_retestButton, "重新并发测试全部 90 个候选 IP；完成后“应用”会使用这次的最新结果");
            _toolTip.SetToolTip(_rollbackButton, "只删除带 #MC_ACCEL 标记的行，随后刷新 DNS");
            _toolTip.SetToolTip(_openHostsButton, "使用记事本打开本机 hosts 文件");
            _toolTip.SetToolTip(_exitButton, "退出程序");

            _adminLabel = new Label();
            _adminLabel.AutoSize = true;
            _adminLabel.Font = _noteFont;
            _adminLabel.ForeColor = _isAdministrator ? FastGreen : SlowRed;
            _adminLabel.Text = _isAdministrator ? "权限：管理员" : "权限：普通用户（无法修改 hosts）";
            _adminLabel.Margin = new Padding(0, 4, 0, 0);
            _adminLabel.UseMnemonic = false;
            stack.Controls.Add(_adminLabel, 0, 10);

            return group;
        }

        private Button MakeActionButton(string text, bool primary, int height, int bottomMargin)
        {
            Button button = new Button();
            button.Text = text;
            button.Font = primary ? _primaryButtonFont : _buttonFont;
            button.AutoSize = false;
            button.Dock = DockStyle.Fill;
            button.Height = height;
            button.Margin = new Padding(0, 0, 0, bottomMargin);
            button.FlatStyle = FlatStyle.Flat;
            button.UseVisualStyleBackColor = false;
            button.Cursor = Cursors.Hand;
            button.TabStop = true;

            if (primary)
            {
                button.BackColor = Accent;
                button.ForeColor = Color.White;
                button.FlatAppearance.BorderSize = 0;
                button.FlatAppearance.MouseOverBackColor = AccentHover;
                button.FlatAppearance.MouseDownBackColor = AccentPressed;
            }
            else
            {
                button.BackColor = Color.White;
                button.ForeColor = TextMain;
                button.FlatAppearance.BorderSize = 1;
                button.FlatAppearance.BorderColor = ButtonBorder;
                button.FlatAppearance.MouseOverBackColor = ButtonHover;
                button.FlatAppearance.MouseDownBackColor = ButtonPressed;
            }

            return button;
        }

        private void AdjustColumnWidths()
        {
            if (_listView == null || _listView.Columns.Count < 4) return;
            int width = _listView.ClientSize.Width;
            if (width <= 0) return;

            float scale = _listView.DeviceDpi / 96F;
            int rank = (int)Math.Round(56F * scale);
            int latency = (int)Math.Round(90F * scale);
            int status = (int)Math.Round(135F * scale);
            int scroll = SystemInformation.VerticalScrollBarWidth + (int)Math.Round(6F * scale);
            int ip = width - rank - latency - status - scroll;
            int minIp = (int)Math.Round(170F * scale);
            if (ip < minIp) ip = minIp;

            _listView.BeginUpdate();
            try
            {
                _listView.Columns[0].Width = rank;
                _listView.Columns[1].Width = ip;
                _listView.Columns[2].Width = latency;
                _listView.Columns[3].Width = status;
            }
            finally
            {
                _listView.EndUpdate();
            }
        }

        private void StartMeasurement()
        {
            if (_isMeasuring || _closing || IsDisposed) return;

            _isMeasuring = true;
            _latestSorted = null;
            _latestBest = null;
            int generation = ++_measurementGeneration;
            _measureWatch = Stopwatch.StartNew();

            _applyButton.Enabled = false;
            _retestButton.Enabled = false;
            PopulatePendingRows("测速中…", "等待结果");
            if (_listView.CanFocus) _listView.Focus();

            _summaryLabel.Text = "正在测速：90 个候选 IP · TCP 443 · 超时 " +
                                 _options.TimeoutMs.ToString(CultureInfo.InvariantCulture) + " ms…";
            _summaryLabel.ForeColor = TextMain;
            _bestIpLabel.Text = "测速中…";
            _bestIpLabel.ForeColor = TextMuted;
            _bestLatencyLabel.Text = "请稍候";
            _bestLatencyLabel.ForeColor = TextMuted;
            _lastTestLabel.Text = "自动测速进行中，完成后显示最新结果";

            Thread worker = new Thread(delegate()
            {
                LatencyResult[] results = null;
                Exception error = null;
                try
                {
                    results = TcpLatencyTester.Test(RuleData.CandidateIps, RuleData.Port, _options.TimeoutMs);
                }
                catch (Exception ex)
                {
                    error = ex;
                }

                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke(new Action(delegate { OnMeasurementFinished(generation, results, error); }));
                    }
                }
                catch
                {
                    // The form was closed while the measurement was still running.
                }
            });
            worker.IsBackground = true;
            worker.Name = "Minecraft hosts latency measurement";
            worker.Start();
        }

        private void OnRetestClicked(object sender, EventArgs e)
        {
            StartMeasurement();
        }

        private void OnMeasurementFinished(int generation, LatencyResult[] results, Exception error)
        {
            if (_closing || IsDisposed || generation != _measurementGeneration) return;

            if (_measureWatch != null) _measureWatch.Stop();
            double seconds = _measureWatch == null ? 0D : _measureWatch.Elapsed.TotalSeconds;
            _isMeasuring = false;
            _applyButton.Enabled = true;
            _retestButton.Enabled = true;

            if (error != null)
            {
                _latestSorted = null;
                _latestBest = null;
                PopulatePendingRows("测速失败", "请重试");
                _summaryLabel.Text = "测速失败：" + OneLine(error.Message);
                _summaryLabel.ForeColor = SlowRed;
                _bestIpLabel.Text = "测速失败";
                _bestIpLabel.ForeColor = SlowRed;
                _bestLatencyLabel.Text = "请点击“重新测速”重试";
                _bestLatencyLabel.ForeColor = SlowRed;
                _lastTestLabel.Text = "没有采用旧结果";
                if (ContainsFocus) _listView.Focus();
                return;
            }

            List<LatencyResult> sorted = SortResults(results);
            LatencyResult best = null;
            int responsive = 0;
            for (int i = 0; i < sorted.Count; i++)
            {
                if (sorted[i].Success)
                {
                    responsive++;
                    if (best == null) best = sorted[i];
                }
            }

            _latestSorted = sorted;
            _latestBest = best;
            RenderResults(sorted, best, responsive, sorted.Count - responsive, seconds);

            _lastTestLabel.Text = "最新测速：" + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            if (best == null)
            {
                _summaryLabel.Text = "测速完成：没有可用的 IP · 超时/失败 " + sorted.Count + " 个 · 用时 " +
                                     seconds.ToString("0.0", CultureInfo.InvariantCulture) + " 秒";
                _summaryLabel.ForeColor = SlowRed;
                _bestIpLabel.Text = "无可用 IP";
                _bestIpLabel.ForeColor = SlowRed;
                _bestLatencyLabel.Text = "请点击“重新测速”";
                _bestLatencyLabel.ForeColor = SlowRed;
            }
            else
            {
                _summaryLabel.Text = "测速完成：响应 " + responsive + " 个 · 超时/失败 " + (sorted.Count - responsive) +
                                     " 个 · 用时 " + seconds.ToString("0.0", CultureInfo.InvariantCulture) + " 秒";
                _summaryLabel.ForeColor = TextMain;
                _bestIpLabel.Text = best.Ip;
                _bestIpLabel.ForeColor = TextMain;
                _bestLatencyLabel.Text = best.LatencyMs.ToString(CultureInfo.InvariantCulture) + " ms · 最低延迟";
                _bestLatencyLabel.ForeColor = FastGreen;
            }

            if (ContainsFocus) _listView.Focus();
        }

        private void RenderResults(List<LatencyResult> sorted, LatencyResult best, int responsive, int failed, double seconds)
        {
            _listView.BeginUpdate();
            try
            {
                _listView.Items.Clear();
                for (int i = 0; i < sorted.Count; i++)
                {
                    LatencyResult r = sorted[i];
                    bool isBest = best != null && i == 0 && r.Success;
                    string delayText = r.Success
                        ? r.LatencyMs.ToString(CultureInfo.InvariantCulture) + " ms"
                        : (r.Error == "超时" ? "超时" : "失败");
                    string statusText = r.Success ? (isBest ? "最低延迟" : "可用") : "无响应";
                    Color delayColor = r.Success ? LatencyColor(r.LatencyMs) : TimeoutGray;

                    ListViewItem item = new ListViewItem((i + 1).ToString(CultureInfo.InvariantCulture));
                    item.SubItems.Add(r.Ip);
                    item.SubItems.Add(delayText);
                    item.SubItems.Add(statusText);
                    item.UseItemStyleForSubItems = false;
                    item.ForeColor = TextMain;
                    item.BackColor = Surface;
                    item.Tag = r;
                    item.SubItems[0].Font = _monoFont;
                    item.SubItems[1].Font = _monoFont;
                    item.SubItems[2].Font = isBest ? _monoBoldFont : _monoFont;
                    item.SubItems[3].Font = _baseFont;
                    item.SubItems[2].ForeColor = delayColor;
                    item.SubItems[3].ForeColor = r.Success ? (isBest ? FastGreen : TextMuted) : TimeoutGray;
                    item.ToolTipText = r.Success
                        ? "候选序号 " + (r.Index + 1).ToString(CultureInfo.InvariantCulture) + "；延迟 " +
                          r.LatencyMs.ToString(CultureInfo.InvariantCulture) + " ms"
                        : "候选序号 " + (r.Index + 1).ToString(CultureInfo.InvariantCulture) + "；" +
                          (string.IsNullOrEmpty(r.Error) ? "连接失败" : r.Error);
                    _listView.Items.Add(item);
                }
            }
            finally
            {
                _listView.EndUpdate();
            }

            if (_listView.Items.Count > 0) _listView.SelectedIndices.Clear();
            _listView.Enabled = true;
            AdjustColumnWidths();
        }

        private void PopulatePendingRows(string delayText, string statusText)
        {
            _listView.BeginUpdate();
            try
            {
                _listView.Items.Clear();
                for (int i = 0; i < RuleData.CandidateIps.Length; i++)
                {
                    ListViewItem item = new ListViewItem((i + 1).ToString(CultureInfo.InvariantCulture));
                    item.SubItems.Add(RuleData.CandidateIps[i]);
                    item.SubItems.Add(delayText);
                    item.SubItems.Add(statusText);
                    item.UseItemStyleForSubItems = false;
                    item.ForeColor = TextMain;
                    item.BackColor = Surface;
                    item.SubItems[0].Font = _monoFont;
                    item.SubItems[1].Font = _monoFont;
                    item.SubItems[2].Font = _monoFont;
                    item.SubItems[3].Font = _baseFont;
                    item.SubItems[2].ForeColor = TimeoutGray;
                    item.SubItems[3].ForeColor = TimeoutGray;
                    item.ToolTipText = RuleData.CandidateIps[i] + " · " + statusText;
                    _listView.Items.Add(item);
                }
            }
            finally
            {
                _listView.EndUpdate();
            }

            if (_listView.Items.Count > 0) _listView.SelectedIndices.Clear();
            AdjustColumnWidths();
        }

        private static List<LatencyResult> SortResults(LatencyResult[] results)
        {
            List<LatencyResult> sorted = new List<LatencyResult>(results);
            sorted.Sort(delegate(LatencyResult a, LatencyResult b)
            {
                if (a.Success != b.Success) return a.Success ? -1 : 1;
                if (a.Success)
                {
                    int latencyCompare = a.LatencyMs.CompareTo(b.LatencyMs);
                    if (latencyCompare != 0) return latencyCompare;
                }
                return a.Index.CompareTo(b.Index);
            });
            return sorted;
        }

        private static Color LatencyColor(int latencyMs)
        {
            if (latencyMs <= 80) return FastGreen;
            if (latencyMs <= 120) return MediumOrange;
            return SlowRed;
        }

        private static string OneLine(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            text = text.Replace("\r", " ").Replace("\n", " ").Trim();
            if (text.Length > 300) text = text.Substring(0, 300) + "…";
            return text;
        }

        private void OnApplyClicked(object sender, EventArgs e)
        {
            if (_isMeasuring) return;

            LatencyResult best = _latestBest;
            if (best == null)
            {
                MessageBox.Show(
                    this,
                    "没有可应用的 IP。\n\n最新一次测速中没有响应成功的候选 IP。请点击“重新测速”后再试。",
                    "应用结果",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (!_isAdministrator)
            {
                ShowOperationFailure("修改失败", new UnauthorizedAccessException("本程序当前没有管理员权限。"), "应用结果");
                return;
            }

            try
            {
                UseWaitCursor = true;
                HostsOperationResult result = HostsStore.Apply(_options.HostsPath, best.Ip, _options.BackupRoot);

                StringBuilder message = new StringBuilder();
                message.Append("修改成功。\n\n");
                message.Append("已将 9 个 Minecraft 域名指向 ").Append(best.Ip)
                    .Append("（").Append(best.LatencyMs.ToString(CultureInfo.InvariantCulture)).Append(" ms），并已刷新 DNS。");
                if (!string.IsNullOrEmpty(result.BackupPath))
                {
                    message.Append("\n\n写入前备份：\n").Append(result.BackupPath);
                }
                if (!result.DnsFlushed)
                {
                    message.Append("\n\n注意：hosts 已保存，但刷新 DNS 缓存失败。\n").Append(result.DnsWarning)
                        .Append("\n请手动运行 ipconfig /flushdns，或重启游戏/启动器。");
                }

                MessageBox.Show(
                    this,
                    message.ToString(),
                    "应用结果",
                    MessageBoxButtons.OK,
                    result.DnsFlushed ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                ShowOperationFailure("修改失败", ex, "应用结果");
            }
            finally
            {
                UseWaitCursor = false;
            }
        }

        private void OnRollbackClicked(object sender, EventArgs e)
        {
            if (!_isAdministrator)
            {
                ShowOperationFailure("回滚失败", new UnauthorizedAccessException("本程序当前没有管理员权限。"), "回滚结果");
                return;
            }

            try
            {
                UseWaitCursor = true;
                HostsOperationResult result = HostsStore.Rollback(_options.HostsPath);

                if (!result.Changed)
                {
                    MessageBox.Show(
                        this,
                        "回滚成功。\n\n没有发现本程序写入的 #MC_ACCEL 记录，hosts 未改动。",
                        "回滚结果",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                StringBuilder message = new StringBuilder();
                message.Append("回滚成功。\n\n已移除 ")
                    .Append(result.RemovedCount.ToString(CultureInfo.InvariantCulture))
                    .Append(" 条 #MC_ACCEL 记录。");
                if (result.DnsFlushed)
                {
                    message.Append("\n\n并已刷新 DNS。");
                }
                else
                {
                    message.Append("\n\n注意：hosts 已回滚，但刷新 DNS 缓存失败。\n").Append(result.DnsWarning)
                        .Append("\n请手动运行 ipconfig /flushdns，或重启游戏/启动器。");
                }

                MessageBox.Show(
                    this,
                    message.ToString(),
                    "回滚结果",
                    MessageBoxButtons.OK,
                    result.DnsFlushed ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                ShowOperationFailure("回滚失败", ex, "回滚结果");
            }
            finally
            {
                UseWaitCursor = false;
            }
        }

        private void OnOpenHostsClicked(object sender, EventArgs e)
        {
            try
            {
                if (!File.Exists(_options.HostsPath))
                {
                    MessageBox.Show(
                        this,
                        "找不到 hosts 文件：\n" + _options.HostsPath,
                        "打开 hosts 文件",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = "notepad.exe";
                info.Arguments = "\"" + _options.HostsPath + "\"";
                info.UseShellExecute = true;
                Process.Start(info);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "无法打开 hosts 文件。\n\n" + ex.Message,
                    "打开 hosts 文件",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void OnExitClicked(object sender, EventArgs e)
        {
            Close();
        }

        private void ShowOperationFailure(string action, Exception ex, string title)
        {
            StringBuilder message = new StringBuilder();
            message.Append(action).Append("。\n\n");
            message.Append("可能被杀软/安全软件拦截，或程序没有使用管理员权限运行。\n");
            message.Append("请尝试右键单击本程序并选择“以管理员身份运行”，或允许本程序修改 hosts 后重试。");
            if (ex != null && !string.IsNullOrWhiteSpace(ex.Message))
            {
                message.Append("\n\n错误信息：").Append(OneLine(ex.Message));
            }

            MessageBox.Show(
                this,
                message.ToString(),
                title,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
