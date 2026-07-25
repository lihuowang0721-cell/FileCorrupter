using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;

// ================================================================
//  Theme: centralized colors & fonts
// ================================================================
static class Theme
{
    public static readonly Color Primary = Color.FromArgb(99, 102, 241);      // Indigo-500
    public static readonly Color PrimaryHover = Color.FromArgb(129, 140, 248); // Indigo-400
    public static readonly Color PrimaryDark = Color.FromArgb(79, 70, 229);    // Indigo-600
    public static readonly Color PrimaryLight = Color.FromArgb(238, 242, 255); // Indigo-50
    public static readonly Color Accent = Color.FromArgb(16, 185, 129);        // Emerald-500
    public static readonly Color Danger = Color.FromArgb(239, 68, 68);         // Red-500
    public static readonly Color DangerHover = Color.FromArgb(248, 113, 113);  // Red-400
    public static readonly Color Warning = Color.FromArgb(245, 158, 11);       // Amber-500
    public static readonly Color Bg = Color.FromArgb(249, 250, 251);           // Gray-50
    public static readonly Color CardBg = Color.FromArgb(255, 255, 255);
    public static readonly Color CardBorder = Color.FromArgb(229, 231, 235);   // Gray-200
    public static readonly Color Text = Color.FromArgb(17, 24, 39);            // Gray-900
    public static readonly Color TextMuted = Color.FromArgb(107, 114, 128);    // Gray-500
    public static readonly Color TextLight = Color.FromArgb(156, 163, 175);    // Gray-400

    public static readonly Font FontTitle = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold);
    public static readonly Font FontSubtitle = new Font("Microsoft YaHei UI", 9F);
    public static readonly Font FontSection = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
    public static readonly Font FontBody = new Font("Microsoft YaHei UI", 9F);
    public static readonly Font FontSmall = new Font("Microsoft YaHei UI", 8F);
    public static readonly Font FontMono = new Font("Consolas", 9F);
}

// ================================================================
//  RoundedCard: card container with shadow-like border
// ================================================================
class RoundedCard : Panel
{
    int radius = 10;

    public RoundedCard()
    {
        BackColor = Theme.CardBg;
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
        GraphicsPath path = GetRoundedPath(rect, radius);
        using (var brush = new SolidBrush(Theme.CardBg))
            g.FillPath(brush, path);
        using (var pen = new Pen(Theme.CardBorder, 1))
            g.DrawPath(pen, path);
    }

    public static GraphicsPath GetRoundedPath(Rectangle rect, int r)
    {
        GraphicsPath path = new GraphicsPath();
        int d = r * 2;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

// ================================================================
//  AnimatedButton: smooth hover/press with easing
// ================================================================
class AnimatedButton : Button
{
    public Color BaseColor { get; set; }
    public Color HoverColor { get; set; }
    public Color PressColor { get; set; }

    System.Windows.Forms.Timer animTimer;
    float animState = 0f;     // 0 = normal, 1 = hover, 2 = press
    float targetState = 0f;
    bool isHovered, isPressed;

    public AnimatedButton()
    {
        BaseColor = Theme.Primary;
        HoverColor = Theme.PrimaryHover;
        PressColor = Theme.PrimaryDark;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        ForeColor = Color.White;
        Font = Theme.FontBody;
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        animTimer = new System.Windows.Forms.Timer { Interval = 15 };
        animTimer.Tick += OnAnimTick;
    }

    void OnAnimTick(object s, EventArgs e)
    {
        float diff = targetState - animState;
        if (Math.Abs(diff) < 0.02f) { animState = targetState; animTimer.Stop(); }
        else animState += diff * 0.25f;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { isHovered = true; targetState = 1f; animTimer.Start(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { isHovered = false; isPressed = false; targetState = 0f; animTimer.Start(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { isPressed = true; targetState = 2f; animTimer.Start(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { isPressed = false; targetState = isHovered ? 1f : 0f; animTimer.Start(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);

        Color c;
        if (!Enabled) c = Color.FromArgb(120, BaseColor);
        else if (animState < 0.5f)
            c = Interpolate(BaseColor, HoverColor, animState * 2f);
        else if (animState < 1.5f)
            c = Interpolate(HoverColor, PressColor, (animState - 1f) * 2f);
        else
            c = PressColor;

        int r = 8;
        GraphicsPath path = RoundedCard.GetRoundedPath(rect, r);
        using (var brush = new SolidBrush(c))
            g.FillPath(brush, path);

        // subtle top highlight
        using (var hlBrush = new LinearGradientBrush(
            new Rectangle(rect.X, rect.Y, rect.Width, rect.Height / 2),
            Color.FromArgb(40, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
            g.FillPath(hlBrush, path);

        TextRenderer.DrawText(g, Text, Font, rect, ForeColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    Color Interpolate(Color a, Color b, float t)
    {
        t = Math.Max(0f, Math.Min(1f, t));
        return Color.FromArgb(
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }
}

// ================================================================
//  GradientProgressBar: custom gradient fill
// ================================================================
class GradientProgressBar : Control
{
    int val = 0, max = 100;
    Color startColor = Theme.Primary;
    Color endColor = Color.FromArgb(129, 140, 248);

    public int Value { get { return val; } set { val = Math.Max(0, Math.Min(value, max)); Invalidate(); } }
    public int Maximum { get { return max; } set { max = value; Invalidate(); } }

    public GradientProgressBar()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Height = 8;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
        GraphicsPath path = RoundedCard.GetRoundedPath(rect, 4);
        using (var bgBrush = new SolidBrush(Color.FromArgb(235, 237, 242)))
            g.FillPath(bgBrush, path);

        if (max > 0 && val > 0)
        {
            double frac = (double)val / max;
            int fillW = (int)((Width - 1) * frac);
            if (fillW < 4) fillW = 4;
            Rectangle fillRect = new Rectangle(0, 0, fillW, Height - 1);
            GraphicsPath fillPath = RoundedCard.GetRoundedPath(fillRect, 4);
            using (var gradBrush = new LinearGradientBrush(
                new Rectangle(0, 0, Width, Height), startColor, endColor, 0f))
                g.FillPath(gradBrush, fillPath);
        }
    }
}

// ================================================================
//  Data classes
// ================================================================
public class FileEntry { public string Path; public string BaseFolder; }

// ================================================================
//  Main Application
// ================================================================
public class FileCorrupterApp : Form
{
    const long STREAM_THRESHOLD = 64L * 1024 * 1024;
    const int STREAM_CHUNK = 4 * 1024 * 1024;

    // State
    List<FileEntry> selectedFiles = new List<FileEntry>();
    string outputDir = "";
    double corruptionRatio = 30.0;
    string mode = "copy";
    string corruptionMethod = "delete";
    int chunkMin = 10, chunkMax = 500;
    bool keepStructure = true;
    volatile bool isRunning = false;
    volatile bool cancelFlag = false;
    Thread workerThread;

    // UI Controls
    ListBox fileListbox;
    Label fileCountLabel;
    ComboBox modeCombo, methodCombo;
    TextBox outputDirBox;
    AnimatedButton browseOutputBtn, startBtn, cancelBtn;
    TrackBar ratioTrackBar;
    Label ratioLabel;
    NumericUpDown chunkMinNum, chunkMaxNum;
    CheckBox keepStructureCheck;
    GradientProgressBar progressBar, subProgressBar;
    Label progressLabel, subProgressLabel;
    RichTextBox logTextBox;
    Label statusLabel;

    public FileCorrupterApp()
    {
        Text = "文件损坏器";
        ClientSize = new Size(800, 720);
        MinimumSize = new Size(760, 680);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Bg;
        Font = Theme.FontBody;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        DoubleBuffered = true;
        BuildUI();
        OnModeChanged();
        Log("程序已启动，请选择要操作的文件。", "info");
    }

    // ================================================================
    //  UI Build — card-based layout, 8px grid
    // ================================================================
    void BuildUI()
    {
        int margin = 16;
        int cardW = ClientSize.Width - margin * 2;
        int y = margin;

        // ===== Header Card =====
        var headerCard = new RoundedCard();
        headerCard.Location = new Point(margin, y);
        headerCard.Size = new Size(cardW, 64);
        Controls.Add(headerCard);

        headerCard.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, headerCard.Width - 1, headerCard.Height - 1);
            GraphicsPath path = RoundedCard.GetRoundedPath(rect, 10);
            using (var brush = new LinearGradientBrush(rect, Theme.PrimaryDark, Theme.Primary, 0f))
                g.FillPath(brush, path);
            // Decorative circles
            using (var b = new SolidBrush(Color.FromArgb(25, 255, 255, 255)))
            {
                g.FillEllipse(b, headerCard.Width - 90, -20, 100, 100);
                g.FillEllipse(b, headerCard.Width - 50, 20, 60, 60);
            }
            TextRenderer.DrawText(g, "  \u26A0  文件损坏器", Theme.FontTitle,
                new Rectangle(20, 10, 400, 40), Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, "文件完整性测试工具", Theme.FontSubtitle,
                new Rectangle(20, 38, 400, 20), Color.FromArgb(200, 210, 255),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        };
        y += headerCard.Height + margin;

        // ===== File Selection Card =====
        var fileCard = new RoundedCard();
        fileCard.Location = new Point(margin, y);
        fileCard.Size = new Size(cardW, 140);
        Controls.Add(fileCard);

        var fileTitle = MakeSectionLabel("\u2709  文件选择");
        fileTitle.Location = new Point(16, 10);
        fileCard.Controls.Add(fileTitle);

        int fy = 34;
        var btnFiles = new AnimatedButton();
        btnFiles.Text = "选择文件";
        btnFiles.BaseColor = Theme.Primary; btnFiles.HoverColor = Theme.PrimaryHover; btnFiles.PressColor = Theme.PrimaryDark;
        btnFiles.Location = new Point(16, fy);
        btnFiles.Size = new Size(90, 30);
        btnFiles.Click += (s, e) => SelectFiles();
        fileCard.Controls.Add(btnFiles);

        var btnFolder = new AnimatedButton();
        btnFolder.Text = "选择文件夹";
        btnFolder.BaseColor = Theme.Primary; btnFolder.HoverColor = Theme.PrimaryHover; btnFiles.PressColor = Theme.PrimaryDark;
        btnFolder.Location = new Point(114, fy);
        btnFolder.Size = new Size(95, 30);
        btnFolder.Click += (s, e) => SelectFolder();
        fileCard.Controls.Add(btnFolder);

        var btnClear = new AnimatedButton();
        btnClear.Text = "清空";
        btnClear.BaseColor = Color.FromArgb(156, 163, 175);
        btnClear.HoverColor = Color.FromArgb(180, 185, 195);
        btnClear.PressColor = Color.FromArgb(120, 125, 135);
        btnClear.Location = new Point(217, fy);
        btnClear.Size = new Size(65, 30);
        btnClear.Click += (s, e) => ClearFiles();
        fileCard.Controls.Add(btnClear);

        fileCountLabel = new Label();
        fileCountLabel.Text = "已选择 0 个文件";
        fileCountLabel.Location = new Point(295, fy + 7);
        fileCountLabel.AutoSize = true;
        fileCountLabel.ForeColor = Theme.TextMuted;
        fileCountLabel.Font = Theme.FontBody;
        fileCard.Controls.Add(fileCountLabel);

        fy += 36;
        fileListbox = new ListBox();
        fileListbox.Location = new Point(16, fy);
        fileListbox.Size = new Size(cardW - 32, 58);
        fileListbox.Font = Theme.FontMono;
        fileListbox.BorderStyle = BorderStyle.None;
        fileListbox.BackColor = Color.FromArgb(249, 250, 251);
        fileListbox.IntegralHeight = false;
        fileListbox.SelectionMode = SelectionMode.MultiExtended;
        fileCard.Controls.Add(fileListbox);

        y += fileCard.Height + margin;

        // ===== Settings Card =====
        var settingsCard = new RoundedCard();
        settingsCard.Location = new Point(margin, y);
        settingsCard.Size = new Size(cardW, 180);
        Controls.Add(settingsCard);

        var settingsTitle = MakeSectionLabel("\u2699  参数设置");
        settingsTitle.Location = new Point(16, 10);
        settingsCard.Controls.Add(settingsTitle);

        int sy = 34;
        // Mode
        var modeLabel = MakeFieldLabel("模式");
        modeLabel.Location = new Point(16, sy + 5);
        settingsCard.Controls.Add(modeLabel);

        modeCombo = new ComboBox();
        modeCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        modeCombo.Items.AddRange(new object[] { "操作副本（安全）", "原地操作（危险）" });
        modeCombo.SelectedIndex = 0;
        modeCombo.Location = new Point(70, sy);
        modeCombo.Size = new Size(150, 30);
        modeCombo.FlatStyle = FlatStyle.Flat;
        modeCombo.SelectedIndexChanged += (s, e) => OnModeChanged();
        settingsCard.Controls.Add(modeCombo);

        // Method
        var methodLabel = MakeFieldLabel("方式");
        methodLabel.Location = new Point(245, sy + 5);
        settingsCard.Controls.Add(methodLabel);

        methodCombo = new ComboBox();
        methodCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        methodCombo.Items.AddRange(new object[] {
            "删除内容", "随机覆盖", "文件头破坏",
            "XOR加密", "零填充", "尾部截断",
            "网络传输损坏"
        });
        methodCombo.SelectedIndex = 0;
        methodCombo.Location = new Point(305, sy);
        methodCombo.Size = new Size(180, 30);
        methodCombo.FlatStyle = FlatStyle.Flat;
        methodCombo.SelectedIndexChanged += (s, e) => OnMethodChanged();
        settingsCard.Controls.Add(methodCombo);

        sy += 36;
        // Output dir
        var outputLabel = MakeFieldLabel("输出");
        outputLabel.Location = new Point(16, sy + 5);
        settingsCard.Controls.Add(outputLabel);

        outputDirBox = new TextBox();
        outputDirBox.Location = new Point(70, sy);
        outputDirBox.Size = new Size(cardW - 70 - 90 - 16, 30);
        outputDirBox.ReadOnly = true;
        outputDirBox.BorderStyle = BorderStyle.FixedSingle;
        outputDirBox.BackColor = Color.FromArgb(249, 250, 251);
        outputDirBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        settingsCard.Controls.Add(outputDirBox);

        browseOutputBtn = new AnimatedButton();
        browseOutputBtn.Text = "浏览";
        browseOutputBtn.BaseColor = Color.FromArgb(156, 163, 175);
        browseOutputBtn.HoverColor = Color.FromArgb(180, 185, 195);
        browseOutputBtn.PressColor = Color.FromArgb(120, 125, 135);
        browseOutputBtn.Location = new Point(cardW - 90, sy);
        browseOutputBtn.Size = new Size(72, 30);
        browseOutputBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        browseOutputBtn.Click += (s, e) => SelectOutputDir();
        settingsCard.Controls.Add(browseOutputBtn);

        sy += 36;
        // Ratio
        var ratioLabel2 = MakeFieldLabel("比例");
        ratioLabel2.Location = new Point(16, sy + 8);
        settingsCard.Controls.Add(ratioLabel2);

        ratioTrackBar = new TrackBar();
        ratioTrackBar.Location = new Point(70, sy);
        ratioTrackBar.Size = new Size(cardW - 70 - 80, 45);
        ratioTrackBar.Minimum = 1; ratioTrackBar.Maximum = 100; ratioTrackBar.Value = 30;
        ratioTrackBar.TickFrequency = 10;
        ratioTrackBar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        ratioTrackBar.Scroll += (s, e) => { ratioLabel.Text = ratioTrackBar.Value + "%"; corruptionRatio = ratioTrackBar.Value; };
        settingsCard.Controls.Add(ratioTrackBar);

        ratioLabel = new Label();
        ratioLabel.Text = "30%";
        ratioLabel.Location = new Point(cardW - 70, sy + 8);
        ratioLabel.AutoSize = true;
        ratioLabel.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        ratioLabel.ForeColor = Theme.Primary;
        ratioLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        settingsCard.Controls.Add(ratioLabel);

        sy += 42;
        // Chunk size
        var chunkLabel = MakeFieldLabel("块大小");
        chunkLabel.Location = new Point(16, sy + 5);
        settingsCard.Controls.Add(chunkLabel);

        var minLabel = MakeFieldLabel("最小", true);
        minLabel.Location = new Point(70, sy + 5);
        settingsCard.Controls.Add(minLabel);

        chunkMinNum = new NumericUpDown();
        chunkMinNum.Location = new Point(100, sy);
        chunkMinNum.Size = new Size(60, 30);
        chunkMinNum.Minimum = 1; chunkMinNum.Maximum = 10000; chunkMinNum.Value = 10;
        settingsCard.Controls.Add(chunkMinNum);

        var maxLabel = MakeFieldLabel("最大", true);
        maxLabel.Location = new Point(172, sy + 5);
        settingsCard.Controls.Add(maxLabel);

        chunkMaxNum = new NumericUpDown();
        chunkMaxNum.Location = new Point(202, sy);
        chunkMaxNum.Size = new Size(60, 30);
        chunkMaxNum.Maximum = 100000; chunkMaxNum.Value = 500;
        settingsCard.Controls.Add(chunkMaxNum);

        keepStructureCheck = new CheckBox();
        keepStructureCheck.Text = "保留目录结构";
        keepStructureCheck.Location = new Point(285, sy);
        keepStructureCheck.AutoSize = true;
        keepStructureCheck.Checked = true;
        keepStructureCheck.ForeColor = Theme.TextMuted;
        keepStructureCheck.Font = Theme.FontSmall;
        settingsCard.Controls.Add(keepStructureCheck);

        y += settingsCard.Height + margin;

        // ===== Action Buttons =====
        startBtn = new AnimatedButton();
        startBtn.Text = "\u25B6  开始损坏";
        startBtn.BaseColor = Theme.Primary; startBtn.HoverColor = Theme.PrimaryHover; startBtn.PressColor = Theme.PrimaryDark;
        startBtn.Location = new Point(margin, y);
        startBtn.Size = new Size(130, 38);
        startBtn.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        startBtn.Click += (s, e) => StartCorruption();
        Controls.Add(startBtn);

        cancelBtn = new AnimatedButton();
        cancelBtn.Text = "取消";
        cancelBtn.BaseColor = Theme.Danger; cancelBtn.HoverColor = Theme.DangerHover; cancelBtn.PressColor = Color.FromArgb(200, 50, 50);
        cancelBtn.Location = new Point(margin + 138, y);
        cancelBtn.Size = new Size(90, 38);
        cancelBtn.Enabled = false;
        cancelBtn.Click += (s, e) => Cancel();
        Controls.Add(cancelBtn);

        y += 46;

        // ===== Progress =====
        var progLabel = MakeFieldLabel("总进度");
        progLabel.Location = new Point(margin, y);
        progLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        Controls.Add(progLabel);

        progressBar = new GradientProgressBar();
        progressBar.Location = new Point(margin + 50, y + 2);
        progressBar.Size = new Size(cardW - 50 - 70, 8);
        progressBar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        Controls.Add(progressBar);

        progressLabel = new Label();
        progressLabel.Text = "0 / 0";
        progressLabel.Location = new Point(ClientSize.Width - margin - 60, y);
        progressLabel.AutoSize = true;
        progressLabel.ForeColor = Theme.TextMuted;
        progressLabel.Font = Theme.FontSmall;
        progressLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        Controls.Add(progressLabel);

        y += 20;

        var subLabel = MakeFieldLabel("当前");
        subLabel.Location = new Point(margin, y);
        Controls.Add(subLabel);

        subProgressBar = new GradientProgressBar();
        subProgressBar.Location = new Point(margin + 50, y + 2);
        subProgressBar.Size = new Size(cardW - 50 - 70, 8);
        subProgressBar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        Controls.Add(subProgressBar);

        subProgressLabel = new Label();
        subProgressLabel.Text = "";
        subProgressLabel.Location = new Point(ClientSize.Width - margin - 60, y);
        subProgressLabel.AutoSize = true;
        subProgressLabel.ForeColor = Theme.TextMuted;
        subProgressLabel.Font = Theme.FontSmall;
        subProgressLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        Controls.Add(subProgressLabel);

        y += 22;

        // ===== Log Card =====
        var logCard = new RoundedCard();
        logCard.Location = new Point(margin, y);
        logCard.Size = new Size(cardW, 120);
        logCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        Controls.Add(logCard);

        var logTitle = MakeSectionLabel("\u2261  操作日志");
        logTitle.Location = new Point(16, 8);
        logCard.Controls.Add(logTitle);

        logTextBox = new RichTextBox();
        logTextBox.Location = new Point(16, 30);
        logTextBox.Size = new Size(cardW - 32, 82);
        logTextBox.Font = Theme.FontMono;
        logTextBox.ReadOnly = true;
        logTextBox.WordWrap = false;
        logTextBox.BorderStyle = BorderStyle.None;
        logTextBox.BackColor = Color.FromArgb(249, 250, 251);
        logTextBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        logCard.Controls.Add(logTextBox);

        y += logCard.Height + 8;

        // ===== Status Bar =====
        statusLabel = new Label();
        statusLabel.Text = "  就绪";
        statusLabel.Location = new Point(0, y);
        statusLabel.Size = new Size(ClientSize.Width, 24);
        statusLabel.BackColor = Theme.CardBg;
        statusLabel.ForeColor = Theme.TextMuted;
        statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        statusLabel.Font = Theme.FontSmall;
        statusLabel.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        Controls.Add(statusLabel);

        FormClosing += (s, e) =>
        {
            if (isRunning)
            {
                var r = MessageBox.Show(this, "损坏操作正在进行中，确定要退出吗？",
                    "确认退出", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (r == DialogResult.No) { e.Cancel = true; return; }
                cancelFlag = true;
                if (workerThread != null && workerThread.IsAlive) workerThread.Join(3000);
            }
        };
    }

    Label MakeSectionLabel(string text)
    {
        var l = new Label();
        l.Text = text;
        l.Font = Theme.FontSection;
        l.ForeColor = Theme.Text;
        l.AutoSize = true;
        return l;
    }

    Label MakeFieldLabel(string text, bool small = false)
    {
        var l = new Label();
        l.Text = text;
        l.Font = small ? Theme.FontSmall : Theme.FontBody;
        l.ForeColor = Theme.TextMuted;
        l.AutoSize = true;
        return l;
    }

    // ================================================================
    //  File Selection
    // ================================================================
    void SelectFiles()
    {
        if (isRunning) return;
        var dlg = new OpenFileDialog();
        dlg.Multiselect = true;
        dlg.Title = "选择文件";
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            int added = 0;
            foreach (string f in dlg.FileNames)
                if (!ContainsFile(f)) { selectedFiles.Add(new FileEntry { Path = f, BaseFolder = System.IO.Path.GetDirectoryName(f) }); added++; }
            RefreshFileList();
            Log(string.Format("已添加 {0} 个文件。", added), "info");
        }
    }

    void SelectFolder()
    {
        if (isRunning) return;
        var dlg = new FolderBrowserDialog();
        dlg.Description = "选择文件夹";
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            int count = 0;
            try
            {
                foreach (string f in Directory.GetFiles(dlg.SelectedPath, "*", SearchOption.AllDirectories))
                    if (!ContainsFile(f)) { selectedFiles.Add(new FileEntry { Path = f, BaseFolder = dlg.SelectedPath }); count++; }
            }
            catch (Exception ex) { Log("扫描文件夹失败: " + ex.Message, "error"); }
            RefreshFileList();
            Log(string.Format("从文件夹添加了 {0} 个文件。", count), "info");
        }
    }

    void ClearFiles() { if (isRunning) return; selectedFiles.Clear(); RefreshFileList(); Log("已清空文件列表。", "info"); }
    bool ContainsFile(string path) { foreach (var fe in selectedFiles) if (string.Equals(fe.Path, path, StringComparison.OrdinalIgnoreCase)) return true; return false; }
    void RefreshFileList()
    {
        fileListbox.BeginUpdate(); fileListbox.Items.Clear();
        foreach (var fe in selectedFiles) fileListbox.Items.Add(fe.Path);
        fileListbox.EndUpdate();
        fileCountLabel.Text = string.Format("已选择 {0} 个文件", selectedFiles.Count);
    }

    // ================================================================
    //  Parameters
    // ================================================================
    void OnModeChanged() { mode = (modeCombo.SelectedIndex == 0) ? "copy" : "inplace"; browseOutputBtn.Enabled = (mode == "copy"); }
    void OnMethodChanged() { string[] m = { "delete", "overwrite", "header", "xor", "zero", "truncate", "network" }; corruptionMethod = m[methodCombo.SelectedIndex]; }
    void SelectOutputDir() { var dlg = new FolderBrowserDialog(); dlg.Description = "选择输出目录"; if (dlg.ShowDialog() == DialogResult.OK) { outputDir = dlg.SelectedPath; outputDirBox.Text = outputDir; } }

    // ================================================================
    //  Helpers
    // ================================================================
    long NextLong(Random r, long min, long max)
    {
        if (max <= min) return min;
        long range = max - min;
        if (range <= int.MaxValue) return min + (long)r.Next(0, (int)range);
        byte[] buf = new byte[8]; r.NextBytes(buf);
        long val = BitConverter.ToInt64(buf, 0) & 0x7FFFFFFFFFFFFFFFL;
        return min + (val % range);
    }

    List<long[]> GenerateIntervals(long fileSize, double ratio, int cMin, int cMax, Random r)
    {
        var result = new List<long[]>();
        if (fileSize <= 1) return result;
        long target = (long)(fileSize * ratio / 100.0);
        target = Math.Min(target, fileSize - 1);
        if (target < 1) return result;
        int eMin = Math.Min(cMin, (int)fileSize);
        int eMax = Math.Min(Math.Max(cMax, cMin), (int)fileSize);
        if (eMax < 1) eMax = 1;
        long overscan = (long)(target * 1.5) + 1;
        var intervals = new List<long[]>();
        long acc = 0; int safety = 0; int maxS = Math.Max((int)(overscan * 3), 50000);
        while (acc < overscan && safety < maxS)
        {
            safety++; int cs = r.Next(eMin, eMax + 1); cs = Math.Min(cs, (int)(fileSize - 1)); if (cs < 1) cs = 1;
            long start = NextLong(r, 0, fileSize - cs);
            intervals.Add(new long[] { start, start + cs }); acc += cs;
        }
        intervals.Sort((a, b) => a[0].CompareTo(b[0]));
        var merged = new List<long[]>();
        foreach (var iv in intervals)
        {
            if (merged.Count > 0 && iv[0] <= merged[merged.Count - 1][1])
                merged[merged.Count - 1][1] = Math.Max(merged[merged.Count - 1][1], iv[1]);
            else merged.Add(new long[] { iv[0], iv[1] });
        }
        long total = 0;
        foreach (var m in merged) { if (total >= target) break; result.Add(m); total += (m[1] - m[0]); }
        return result;
    }

    // ================================================================
    //  Corruption Methods
    // ================================================================
    byte[] DeleteInMemory(byte[] data, List<long[]> intervals)
    {
        var parts = new List<byte[]>(); long cursor = 0;
        foreach (var iv in intervals)
        {
            if (iv[0] > cursor) { int len = (int)(iv[0] - cursor); byte[] seg = new byte[len]; Array.Copy(data, cursor, seg, 0, len); parts.Add(seg); }
            cursor = Math.Max(cursor, iv[1]);
        }
        if (cursor < data.Length) { int len = (int)(data.Length - cursor); byte[] seg = new byte[len]; Array.Copy(data, cursor, seg, 0, len); parts.Add(seg); }
        int totalLen = 0; foreach (var p in parts) totalLen += p.Length;
        byte[] result = new byte[totalLen]; int offset = 0;
        foreach (var p in parts) { Array.Copy(p, 0, result, offset, p.Length); offset += p.Length; }
        return result;
    }

    bool DeleteStreaming(string src, string dst, List<long[]> intervals, long fileSize)
    {
        int ivIdx = 0; long pos = 0;
        using (var fin = new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.Read, STREAM_CHUNK))
        using (var fout = new FileStream(dst, FileMode.Create, FileAccess.Write, FileShare.None, STREAM_CHUNK))
        {
            byte[] buf = new byte[STREAM_CHUNK];
            while (pos < fileSize)
            {
                if (cancelFlag) return false;
                int n = (int)Math.Min(STREAM_CHUNK, fileSize - pos);
                int br = fin.Read(buf, 0, n); if (br == 0) break;
                long cs = pos, ce = pos + br, cursor = cs;
                while (ivIdx < intervals.Count && intervals[ivIdx][1] <= cs) ivIdx++;
                int idx = ivIdx;
                while (idx < intervals.Count && intervals[idx][0] < ce)
                {
                    long ist = intervals[idx][0], ien = intervals[idx][1];
                    if (ist > cursor) { int s = (int)(cursor - cs), e = (int)(Math.Min(ist, ce) - cs); fout.Write(buf, s, e - s); }
                    cursor = Math.Max(cursor, ien); idx++;
                }
                if (cursor < ce) { int s = (int)(cursor - cs), e = (int)(ce - cs); fout.Write(buf, s, e - s); }
                pos = ce;
                SetSubProgress((double)pos / fileSize, string.Format("{0:F1} / {1:F1} MB", pos / 1048576.0, fileSize / 1048576.0));
            }
        }
        return true;
    }

    bool OverwriteRandom(string path, List<long[]> intervals, long fileSize, Random r)
    {
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None, STREAM_CHUNK))
        {
            byte[] buf = new byte[STREAM_CHUNK]; long done = 0, total = 0;
            foreach (var iv in intervals) total += (iv[1] - iv[0]);
            if (total == 0) return true;
            foreach (var iv in intervals)
            {
                if (cancelFlag) return false;
                long start = iv[0], end = Math.Min(iv[1], fileSize), len = end - start;
                fs.Position = start;
                while (len > 0) { if (cancelFlag) return false; int n = (int)Math.Min(STREAM_CHUNK, len); r.NextBytes(buf); fs.Write(buf, 0, n); len -= n; done += n; SetSubProgress((double)done / total, string.Format("{0:F1} / {1:F1} MB", done / 1048576.0, total / 1048576.0)); }
            }
        }
        return true;
    }

    bool DestroyHeader(string path, long fileSize, int headerSize, Random r)
    {
        int size = Math.Min(headerSize, (int)fileSize); if (size < 1) size = 1;
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None, size))
        { byte[] buf = new byte[size]; r.NextBytes(buf); fs.Write(buf, 0, size); }
        SetSubProgress(1.0, string.Format("文件头 {0} 字节已破坏", size)); return true;
    }

    bool XorEncrypt(string src, string dst, long fileSize, Random r)
    {
        byte[] key = new byte[32]; r.NextBytes(key);
        using (var fin = new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.Read, STREAM_CHUNK))
        using (var fout = new FileStream(dst, FileMode.Create, FileAccess.Write, FileShare.None, STREAM_CHUNK))
        {
            byte[] buf = new byte[STREAM_CHUNK]; long pos = 0;
            while (pos < fileSize)
            {
                if (cancelFlag) return false;
                int n = (int)Math.Min(STREAM_CHUNK, fileSize - pos); int br = fin.Read(buf, 0, n); if (br == 0) break;
                for (int i = 0; i < br; i++) buf[i] ^= key[(int)((pos + i) % key.Length)];
                fout.Write(buf, 0, br); pos += br;
                SetSubProgress((double)pos / fileSize, string.Format("{0:F1} / {1:F1} MB", pos / 1048576.0, fileSize / 1048576.0));
            }
        }
        return true;
    }

    bool ZeroFill(string path, List<long[]> intervals, long fileSize)
    {
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None, STREAM_CHUNK))
        {
            byte[] buf = new byte[STREAM_CHUNK]; long done = 0, total = 0;
            foreach (var iv in intervals) total += (iv[1] - iv[0]);
            if (total == 0) return true;
            foreach (var iv in intervals)
            {
                if (cancelFlag) return false;
                long start = iv[0], end = Math.Min(iv[1], fileSize), len = end - start; fs.Position = start;
                while (len > 0) { if (cancelFlag) return false; int n = (int)Math.Min(STREAM_CHUNK, len); fs.Write(buf, 0, n); len -= n; done += n; SetSubProgress((double)done / total, string.Format("{0:F1} / {1:F1} MB", done / 1048576.0, total / 1048576.0)); }
            }
        }
        return true;
    }

    bool TruncateTail(string path, long fileSize, double ratio)
    {
        long newSize = (long)(fileSize * (1.0 - ratio / 100.0)); if (newSize < 0) newSize = 0; if (newSize >= fileSize) return true;
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None)) fs.SetLength(newSize);
        SetSubProgress(1.0, string.Format("{0} -> {1}B", fileSize, newSize)); return true;
    }

    bool NetworkDamage(string path, long fileSize, double ratio, Random r)
    {
        long target = (long)(fileSize * ratio / 100.0); target = Math.Max(target, 3); target = Math.Min(target, fileSize);
        var positions = new HashSet<long>(); int safety = 0; int maxS = Math.Max((int)(target * 5), 100000);
        while (positions.Count < target && safety < maxS) { safety++; positions.Add(NextLong(r, 0, fileSize)); }
        int hc = Math.Min(8, (int)fileSize);
        for (int i = 0; i < hc; i++) positions.Add(i);
        long ts = Math.Max(0, fileSize - 64); int tc = Math.Min(8, (int)(fileSize - ts));
        for (int i = 0; i < tc; i++) positions.Add(ts + i);
        var sorted = new List<long>(positions); sorted.Sort();
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None, STREAM_CHUNK))
        {
            long done = 0, total = sorted.Count;
            foreach (long pos in sorted)
            {
                if (cancelFlag) return false;
                fs.Position = pos; int orig = fs.ReadByte(); if (orig < 0) break;
                byte nv; do { nv = (byte)r.Next(256); } while (nv == orig);
                fs.Position = pos; fs.WriteByte(nv); done++;
                if (done % 5000 == 0) SetSubProgress((double)done / total, string.Format("{0} / {1} 已翻转", done, total));
            }
        }
        SetSubProgress(1.0, string.Format("{0} 字节已翻转", sorted.Count)); return true;
    }

    // ================================================================
    //  Process File
    // ================================================================
    void ProcessFile(FileEntry entry, Random r)
    {
        string srcFile = entry.Path; long fileSize;
        try { fileSize = new FileInfo(srcFile).Length; } catch (Exception ex) { Log("  无法读取: " + ex.Message, "error"); return; }
        if (fileSize == 0) { Log("  空文件，跳过: " + System.IO.Path.GetFileName(srcFile), "warning"); return; }

        string dstFile;
        if (mode == "copy")
        {
            if (string.IsNullOrEmpty(outputDir)) throw new Exception("未设置输出目录");
            Directory.CreateDirectory(outputDir);
            if (keepStructure && !string.IsNullOrEmpty(entry.BaseFolder))
            { string rel = srcFile.Substring(entry.BaseFolder.Length).TrimStart('\\', '/'); dstFile = System.IO.Path.Combine(outputDir, rel); string dd = System.IO.Path.GetDirectoryName(dstFile); if (!string.IsNullOrEmpty(dd)) Directory.CreateDirectory(dd); }
            else { dstFile = GetUniquePath(outputDir, System.IO.Path.GetFileName(srcFile)); }
        }
        else dstFile = srcFile;

        if (mode == "copy" && !string.Equals(srcFile, dstFile, StringComparison.OrdinalIgnoreCase)) File.Copy(srcFile, dstFile, true);

        chunkMin = (int)chunkMinNum.Value; chunkMax = (int)chunkMaxNum.Value;
        string txtFile = dstFile + ".txt"; File.Move(dstFile, txtFile);

        try
        {
            switch (corruptionMethod)
            {
                case "delete": ApplyDelete(txtFile, fileSize, r); break;
                case "overwrite": ApplyOverwrite(txtFile, fileSize, r); break;
                case "header": ApplyHeader(txtFile, fileSize, r); break;
                case "xor": ApplyXor(txtFile, fileSize, r); break;
                case "zero": ApplyZero(txtFile, fileSize, r); break;
                case "truncate": ApplyTruncate(txtFile, fileSize); break;
                case "network": ApplyNetwork(txtFile, fileSize, r); break;
            }
        }
        catch
        {
            if (corruptionMethod == "xor" || corruptionMethod == "delete") { string t = txtFile + ".tmp"; if (File.Exists(t)) File.Delete(t); }
            if (File.Exists(txtFile)) File.Move(txtFile, dstFile); throw;
        }

        File.Move(txtFile, dstFile);
        long newSize = new FileInfo(dstFile).Length;
        Log(string.Format("  [{0}] {1} -> {2} ({3})", GetMethodDesc(), fileSize, newSize, fileSize == newSize ? "大小不变" : string.Format("变化 {0} 字节", newSize - fileSize)), "detail");
    }

    string GetMethodDesc() { switch (corruptionMethod) { case "delete": return "删除内容"; case "overwrite": return "随机覆盖"; case "header": return "文件头破坏"; case "xor": return "XOR加密"; case "zero": return "零填充"; case "truncate": return "尾部截断"; case "network": return "网络损坏"; default: return corruptionMethod; } }

    void ApplyDelete(string txt, long size, Random r)
    {
        var iv = GenerateIntervals(size, corruptionRatio, chunkMin, chunkMax, r); if (iv.Count == 0) { Log("  无需处理的区间", "warning"); return; }
        string tmp = txt + ".tmp";
        try { if (size > STREAM_THRESHOLD) { if (!DeleteStreaming(txt, tmp, iv, size)) { File.Delete(tmp); return; } } else { File.WriteAllBytes(tmp, DeleteInMemory(File.ReadAllBytes(txt), iv)); } File.Delete(txt); File.Move(tmp, txt); }
        catch { if (File.Exists(tmp)) File.Delete(tmp); throw; }
    }
    void ApplyOverwrite(string txt, long size, Random r) { var iv = GenerateIntervals(size, corruptionRatio, chunkMin, chunkMax, r); if (iv.Count == 0) { Log("  无需处理的区间", "warning"); return; } OverwriteRandom(txt, iv, size, r); }
    void ApplyHeader(string txt, long size, Random r) { int mn = Math.Min(chunkMin, (int)size), mx = Math.Min(chunkMax, (int)size); if (mx < mn) mx = mn; int hs = r.Next(mn, mx + 1); Log(string.Format("  破坏文件头 {0} 字节", hs), "detail"); DestroyHeader(txt, size, hs, r); }
    void ApplyXor(string txt, long size, Random r) { string tmp = txt + ".tmp"; try { if (!XorEncrypt(txt, tmp, size, r)) { File.Delete(tmp); return; } File.Delete(txt); File.Move(tmp, txt); } catch { if (File.Exists(tmp)) File.Delete(tmp); throw; } }
    void ApplyZero(string txt, long size, Random r) { var iv = GenerateIntervals(size, corruptionRatio, chunkMin, chunkMax, r); if (iv.Count == 0) { Log("  无需处理的区间", "warning"); return; } ZeroFill(txt, iv, size); }
    void ApplyTruncate(string txt, long size) { TruncateTail(txt, size, corruptionRatio); }
    void ApplyNetwork(string txt, long size, Random r) { Log(string.Format("  网络传输损坏：翻转 {0:F1}% 字节 + 头尾破坏", corruptionRatio), "detail"); NetworkDamage(txt, size, corruptionRatio, r); }

    string GetUniquePath(string dir, string fn) { string p = System.IO.Path.Combine(dir, fn); if (!File.Exists(p)) return p; string n = System.IO.Path.GetFileNameWithoutExtension(fn), e = System.IO.Path.GetExtension(fn); int i = 1; while (true) { p = System.IO.Path.Combine(dir, string.Format("{0}_{1}{2}", n, i, e)); if (!File.Exists(p)) return p; i++; } }

    // ================================================================
    //  Worker
    // ================================================================
    void StartCorruption()
    {
        if (isRunning) return;
        if (selectedFiles.Count == 0) { MessageBox.Show(this, "请先选择要操作的文件。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        corruptionRatio = ratioTrackBar.Value; chunkMin = (int)chunkMinNum.Value; chunkMax = (int)chunkMaxNum.Value; keepStructure = keepStructureCheck.Checked;
        if (mode == "copy" && string.IsNullOrEmpty(outputDir)) { MessageBox.Show(this, "请先选择输出目录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        if (mode == "inplace") { var r = MessageBox.Show(this, "原地操作模式将直接修改原始文件，此操作不可逆！\n\n确定要继续吗？", "危险操作确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning); if (r == DialogResult.No) return; }

        isRunning = true; cancelFlag = false;
        startBtn.Enabled = false; cancelBtn.Enabled = true; modeCombo.Enabled = false; methodCombo.Enabled = false;
        SetSubProgress(0, "");
        Log(string.Format("===== 开始损坏：{0} 个文件，方式 [{1}]，比例 {2}% =====", selectedFiles.Count, GetMethodDesc(), corruptionRatio), "info");
        workerThread = new Thread(new ThreadStart(WorkerRun)); workerThread.IsBackground = true; workerThread.Start();
    }

    void WorkerRun()
    {
        int total = selectedFiles.Count, success = 0, fail = 0; Random r = new Random();
        for (int i = 0; i < total; i++)
        {
            if (cancelFlag) break;
            FileEntry entry = selectedFiles[i];
            SetStatus(string.Format("处理中 ({0}/{1}): {2}", i + 1, total, System.IO.Path.GetFileName(entry.Path)));
            SetProgress(i, total, string.Format("{0} / {1}", i, total));
            try { ProcessFile(entry, r); success++; Log(string.Format("[成功] {0}", System.IO.Path.GetFileName(entry.Path)), "success"); }
            catch (Exception ex) { fail++; Log(string.Format("[失败] {0}: {1}", System.IO.Path.GetFileName(entry.Path), ex.Message), "error"); }
            SetProgress(i + 1, total, string.Format("{0} / {1}", i + 1, total));
        }
        SetSubProgress(0, ""); OnDone(success, fail, total, cancelFlag);
    }

    void Cancel() { if (!isRunning) return; cancelFlag = true; Log("正在取消...", "warning"); cancelBtn.Enabled = false; }

    void OnDone(int success, int fail, int total, bool cancelled)
    {
        UIThread(() =>
        {
            isRunning = false; startBtn.Enabled = true; cancelBtn.Enabled = false; modeCombo.Enabled = true; methodCombo.Enabled = true;
            if (cancelled) { Log(string.Format("===== 已取消：成功 {0}，失败 {1}，共 {2} =====", success, fail, total), "warning"); statusLabel.Text = "  已取消"; statusLabel.ForeColor = Theme.Warning; }
            else { Log(string.Format("===== 完成：成功 {0}，失败 {1}，共 {2} =====", success, fail, total), fail > 0 ? "warning" : "success"); statusLabel.Text = string.Format("  完成（成功 {0}，失败 {1}）", success, fail); statusLabel.ForeColor = fail > 0 ? Theme.Warning : Theme.Accent; }
        });
    }

    // ================================================================
    //  Thread-safe UI
    // ================================================================
    void UIThread(Action action) { if (InvokeRequired) BeginInvoke(action); else action(); }

    void Log(string msg, string level)
    {
        UIThread(() =>
        {
            string ts = DateTime.Now.ToString("HH:mm:ss"); Color c;
            switch (level) { case "success": c = Theme.Accent; break; case "warning": c = Theme.Warning; break; case "error": c = Theme.Danger; break; case "detail": c = Theme.TextLight; break; default: c = Theme.Text; break; }
            logTextBox.SelectionStart = logTextBox.TextLength; logTextBox.SelectionLength = 0; logTextBox.SelectionColor = c;
            logTextBox.AppendText(string.Format("[{0}] {1}\r\n", ts, msg)); logTextBox.ScrollToCaret();
        });
    }

    void SetStatus(string text) { UIThread(() => { statusLabel.Text = "  " + text; statusLabel.ForeColor = Theme.Text; }); }
    void SetProgress(int cur, int total, string label) { UIThread(() => { progressBar.Maximum = total; progressBar.Value = Math.Min(cur, total); progressLabel.Text = label; }); }
    void SetSubProgress(double frac, string label) { UIThread(() => { subProgressBar.Value = (int)Math.Min(frac * 100, 100); subProgressLabel.Text = label; }); }
}

public static class Program
{
    [STAThread]
    public static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new FileCorrupterApp());
    }
}
