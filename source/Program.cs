// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainWindow());
    }
}

sealed class MainWindow : Form
{
    readonly Button pick = new Button { Text = "选择 PDF…", AutoSize = true };
    readonly TextBox file = new TextBox { ReadOnly = true, Dock = DockStyle.Fill, TabStop = false };
    readonly TrackBar strength = new TrackBar { Minimum = 0, Maximum = 4, Value = 2, TickFrequency = 1, LargeChange = 1, Dock = DockStyle.Fill, AccessibleName = "压缩强度" };
    readonly Label preset = new Label { AutoSize = true };
    readonly Button start = new Button { Text = "开始压缩", AutoSize = true, Enabled = false, Padding = new Padding(14, 5, 14, 5) };
    readonly ProgressBar progress = new ProgressBar { Dock = DockStyle.Fill, Style = ProgressBarStyle.Marquee, Visible = false, MarqueeAnimationSpeed = 25 };
    readonly TextBox status = new TextBox { Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, Dock = DockStyle.Fill, BackColor = SystemColors.Control, Text = "选择一个 PDF 文件，压缩结果保存在原目录。", TabStop = false };
    CancellationTokenSource running;
    bool closing;

    public MainWindow()
    {
        SuspendLayout();
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Text = "PDF 压缩";
        Font = new Font("Microsoft YaHei UI", 9F);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(720, 440);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 2, RowCount = 8 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(pick, 0, 0);
        layout.Controls.Add(file, 1, 0);
        var ends = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
        ends.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        ends.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        ends.Controls.Add(new Label { Text = "清晰优先", AutoSize = true }, 0, 0);
        ends.Controls.Add(new Label { Text = "体积优先", AutoSize = true, Anchor = AnchorStyles.Right | AnchorStyles.Top }, 1, 0);
        layout.Controls.Add(ends, 0, 1); layout.SetColumnSpan(ends, 2);
        layout.Controls.Add(strength, 0, 2); layout.SetColumnSpan(strength, 2);
        layout.Controls.Add(preset, 0, 3); layout.SetColumnSpan(preset, 2);
        layout.Controls.Add(start, 0, 4); layout.SetColumnSpan(start, 2);
        layout.Controls.Add(progress, 0, 5); layout.SetColumnSpan(progress, 2);
        layout.Controls.Add(status, 0, 7); layout.SetColumnSpan(status, 2);
        Controls.Add(layout);
        AcceptButton = start;
        strength.ValueChanged += delegate { UpdatePreset(); };
        UpdatePreset();
        pick.Click += delegate {
            using (var dialog = new OpenFileDialog { Filter = "PDF 文件 (*.pdf)|*.pdf", Title = "选择要压缩的 PDF", CheckFileExists = true, Multiselect = false })
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    file.Text = dialog.FileName;
                    start.Enabled = true;
                    status.Text = "结果另存为“原文件名_压缩.pdf”，保留原文件。";
                }
        };
        start.Click += async delegate { await Compress(); };
        FormClosing += delegate(object sender, FormClosingEventArgs e) {
            if (running != null)
            {
                e.Cancel = true;
                closing = true;
                status.Text = "正在停止压缩并清理临时文件…";
                running.Cancel();
            }
        };
        ResumeLayout(true);
    }

    void UpdatePreset()
    {
        string[] names = { "轻度", "较轻", "均衡", "较强", "强力" };
        preset.Text = names[strength.Value] + "  ·  " + Compressor.Dpi[strength.Value] + " DPI  ·  " +
            (strength.Value >= 3 ? "图片清晰度会降低" : "实际缩小比例取决于文件内容");
    }

    async Task Compress()
    {
        string input = file.Text;
        int level = strength.Value;
        running = new CancellationTokenSource();
        pick.Enabled = strength.Enabled = start.Enabled = false;
        progress.Visible = true;
        status.Text = "正在压缩，请稍候…";
        try
        {
            string engine = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "engine", "gswin64c.exe");
            CancellationToken token = running.Token;
            string output = await Task.Run(() => Compressor.Compress(input, level, token, engine));
            if (output == null) status.Text = "当前设置未能缩小文件，未生成副本。原文件保留。";
            else
            {
                long before = new FileInfo(input).Length, after = new FileInfo(output).Length;
                status.Text = String.Format("完成：{0:0.##} MB → {1:0.##} MB，缩小 {2:0.#}%\r\n{3}",
                    before / 1048576.0, after / 1048576.0, (1 - (double)after / before) * 100, output);
            }
        }
        catch (OperationCanceledException) { status.Text = "已停止压缩，原文件保留。"; }
        catch (Exception e)
        {
            status.Text = e is UnauthorizedAccessException ? "无法写入原目录，请将 PDF 放到可写目录后重试。" :
                e is FileNotFoundException ? "找不到 PDF 文件，请重新选择。" :
                "未完成压缩：" + e.Message;
        }
        finally
        {
            running.Dispose(); running = null;
            progress.Visible = false;
            pick.Enabled = strength.Enabled = start.Enabled = true;
            if (closing) Close();
        }
    }
}

