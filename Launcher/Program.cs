using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Net.Http.Json;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json.Serialization;

namespace MuChronosLauncher;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new LauncherForm());
    }
}

internal sealed class LauncherManifest
{
    [JsonPropertyName("serverName")]
    public string ServerName { get; set; } = "MU Chronos";

    [JsonPropertyName("version")]
    public string Version { get; set; } = "v1.0";

    [JsonPropertyName("online")]
    public bool Online { get; set; }

    [JsonPropertyName("connectHost")]
    public string ConnectHost { get; set; } = "play.muchronos.online";

    [JsonPropertyName("connectPort")]
    public int ConnectPort { get; set; } = 44406;

    [JsonPropertyName("totalAccounts")]
    public int TotalAccounts { get; set; }

    [JsonPropertyName("totalCharacters")]
    public int TotalCharacters { get; set; }

    [JsonPropertyName("news")]
    public List<NewsItem> News { get; set; } = [];

    [JsonPropertyName("files")]
    public List<PatchFile> Files { get; set; } = [];
}

internal sealed class NewsItem
{
    [JsonPropertyName("date")]
    public string Date { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("summary")]
    public string Summary { get; set; } = string.Empty;
}

internal sealed class PatchFile
{
    [JsonPropertyName("path")]
    public string Path { get; set; } = string.Empty;

    [JsonPropertyName("size")]
    public long Size { get; set; }

    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = string.Empty;

    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;
}

internal sealed class GoldButton : Control
{
    private bool _hovered;
    private bool _pressed;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool IsPrimary { get; set; } = true;

    public GoldButton()
    {
        this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        this.BackColor = Color.Transparent;
        this.Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { this._hovered = true; this.Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { this._hovered = false; this._pressed = false; this.Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { this._pressed = true; this.Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { this._pressed = false; this.Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(1, 1, this.Width - 3, this.Height - 3);
        using var path = RoundedRect(rect, 8);

        if (this.IsPrimary)
        {
            var c1 = !this.Enabled ? Color.FromArgb(80, 74, 62)
                : this._pressed ? Color.FromArgb(182, 132, 42)
                : this._hovered ? Color.FromArgb(250, 208, 112)
                : Color.FromArgb(232, 184, 82);
            var c2 = !this.Enabled ? Color.FromArgb(52, 48, 42)
                : this._pressed ? Color.FromArgb(132, 92, 24)
                : this._hovered ? Color.FromArgb(204, 148, 46)
                : Color.FromArgb(168, 118, 32);

            using var brush = new LinearGradientBrush(rect, c1, c2, 90f);
            g.FillPath(brush, path);
            using var pen = new Pen(Color.FromArgb(255, 232, 168), 1.3f);
            g.DrawPath(pen, path);

            var txtColor = this.Enabled ? Color.FromArgb(18, 13, 5) : Color.FromArgb(150, 145, 135);
            TextRenderer.DrawText(g, this.Text, this.Font, rect, txtColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        else
        {
            var bg = this._pressed ? Color.FromArgb(220, 38, 42, 58)
                : this._hovered ? Color.FromArgb(215, 34, 38, 54)
                : Color.FromArgb(185, 16, 18, 28);
            using var brush = new SolidBrush(bg);
            g.FillPath(brush, path);
            var border = this._hovered ? Color.FromArgb(224, 179, 84) : Color.FromArgb(115, 224, 179, 84);
            using var pen = new Pen(border, 1.1f);
            g.DrawPath(pen, path);
            TextRenderer.DrawText(g, this.Text, this.Font, rect, Color.FromArgb(236, 232, 222), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        int d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

internal sealed class GoldProgressBar : Control
{
    private double _percent;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public double Percent
    {
        get => this._percent;
        set { this._percent = Math.Clamp(value, 0, 100); this.Invalidate(); }
    }

    public GoldProgressBar()
    {
        this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        this.BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var outer = new Rectangle(0, 0, this.Width - 1, this.Height - 1);
        using var trackBrush = new SolidBrush(Color.FromArgb(200, 10, 11, 16));
        g.FillRectangle(trackBrush, outer);

        int fillW = (int)Math.Round((this.Width - 4) * (this._percent / 100.0));
        if (fillW > 0)
        {
            var fillRect = new Rectangle(2, 2, fillW, this.Height - 4);
            using var fillBrush = new LinearGradientBrush(
                fillRect,
                Color.FromArgb(245, 200, 96),
                Color.FromArgb(182, 116, 26),
                0f);
            g.FillRectangle(fillBrush, fillRect);
        }

        using var borderPen = new Pen(Color.FromArgb(145, 224, 179, 84), 1f);
        g.DrawRectangle(borderPen, outer);
    }
}

internal sealed class LauncherForm : Form
{
    private const string BaseUrl = "https://muchronos.online";
    private const int WmNclButtonDown = 0xA1;
    private const int HtCaption = 0x2;

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(30) };
    private readonly Image? _bgImage;
    private readonly Image? _crestImage;

    private readonly GoldProgressBar _progressBar;
    private readonly GoldButton _playButton;
    private readonly GoldButton _verifyButton;
    private readonly GoldButton _settingsButton;

    private string _connectHost = "play.muchronos.online";
    private int _connectPort = 44406;
    private bool _serverOnline;
    private bool _statusChecked;
    private int _totalChars;
    private string _versionTag = "v1.0";
    private string _patchStatus = "Conectando con MU Chronos...";
    private string _percentText = "0%";
    private List<NewsItem> _news = [];
    private bool _isUpdating;

    public LauncherForm()
    {
        this.Text = "MU Chronos Launcher";
        this.ClientSize = new Size(960, 580);
        this.FormBorderStyle = FormBorderStyle.None;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Color.FromArgb(10, 11, 16);
        this.DoubleBuffered = true;

        this._bgImage = LoadEmbeddedImage("bg.jpg");
        this._crestImage = LoadEmbeddedImage("crest.png");
        this.Icon = LoadEmbeddedIcon("app.ico");

        // Top window buttons (Settings, Minimize, Close)
        var closeBtn = this.CreateTopIconButton("✕", 916, 12, (_, _) => this.Close());
        var minBtn = this.CreateTopIconButton("—", 880, 12, (_, _) => this.WindowState = FormWindowState.Minimized);

        // Right-side Quick Action Links
        int rx = 748;
        this.Controls.Add(this.CreateLinkButton("🌐  Web Oficial", rx, 112, BaseUrl));
        this.Controls.Add(this.CreateLinkButton("✦  Crear Cuenta", rx, 158, $"{BaseUrl}/#cuenta"));
        this.Controls.Add(this.CreateLinkButton("🏆  Rankings", rx, 204, $"{BaseUrl}/#rankings"));
        this.Controls.Add(this.CreateLinkButton("📜  Eventos & Info", rx, 250, $"{BaseUrl}/#eventos"));
        this.Controls.Add(this.CreateLinkButton("📦  Descargas", rx, 296, "https://github.com/AlexGonz27/MuChronos/releases"));

        this._settingsButton = new GoldButton
        {
            Text = "⚙  Configuración",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Location = new Point(rx, 356),
            Size = new Size(184, 38),
            IsPrimary = false,
        };
        this._settingsButton.Click += (_, _) =>
        {
            using var dlg = new SettingsForm();
            dlg.ShowDialog(this);
        };

        this._verifyButton = new GoldButton
        {
            Text = "↻  Verificar Archivos",
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Location = new Point(rx, 402),
            Size = new Size(184, 36),
            IsPrimary = false,
        };
        this._verifyButton.Click += async (_, _) =>
        {
            if (!this._isUpdating)
            {
                await this.CheckAndApplyPatchesAsync();
            }
        };

        // Bottom bar: Progress bar + PLAY button
        this._progressBar = new GoldProgressBar
        {
            Location = new Point(28, 524),
            Size = new Size(696, 22),
            Percent = 0,
        };

        this._playButton = new GoldButton
        {
            Text = "JUGAR",
            Font = new Font("Georgia", 15f, FontStyle.Bold),
            Location = new Point(748, 492),
            Size = new Size(184, 58),
            IsPrimary = true,
            Enabled = false,
        };
        this._playButton.Click += (_, _) => this.LaunchGame();

        this.Controls.AddRange([closeBtn, minBtn, this._settingsButton, this._verifyButton, this._progressBar, this._playButton]);

        this.MouseDown += this.OnDragWindow;
        this.Shown += async (_, _) => await this.CheckAndApplyPatchesAsync();
    }

    private Button CreateTopIconButton(string text, int x, int y, EventHandler onClick)
    {
        var btn = new Button
        {
            Text = text,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Location = new Point(x, y),
            Size = new Size(32, 28),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(160, 14, 15, 22),
            ForeColor = Color.FromArgb(220, 214, 200),
            Cursor = Cursors.Hand,
        };
        btn.FlatAppearance.BorderColor = Color.FromArgb(90, 224, 179, 84);
        btn.Click += onClick;
        return btn;
    }

    private GoldButton CreateLinkButton(string text, int x, int y, string url)
    {
        var btn = new GoldButton
        {
            Text = text,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Location = new Point(x, y),
            Size = new Size(184, 38),
            IsPrimary = false,
        };
        btn.Click += (_, _) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        return btn;
    }

    private void OnDragWindow(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && e.Y < 90)
        {
            ReleaseCapture();
            SendMessage(this.Handle, WmNclButtonDown, HtCaption, 0);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;

        // 1. Background artwork
        if (this._bgImage is not null)
        {
            g.DrawImage(this._bgImage, new Rectangle(0, 0, this.Width, this.Height));
        }

        // 2. Top dark header gradient & bottom dark footer gradient for crisp legibility
        using (var topGrad = new LinearGradientBrush(new Rectangle(0, 0, this.Width, 105), Color.FromArgb(220, 8, 9, 14), Color.FromArgb(0, 8, 9, 14), 90f))
        {
            g.FillRectangle(topGrad, 0, 0, this.Width, 105);
        }

        using (var botGrad = new LinearGradientBrush(new Rectangle(0, 350, this.Width, 230), Color.FromArgb(0, 8, 9, 14), Color.FromArgb(245, 8, 9, 14), 90f))
        {
            g.FillRectangle(botGrad, 0, 350, this.Width, 230);
        }

        // 3. Crest + Brand Title
        if (this._crestImage is not null)
        {
            g.DrawImage(this._crestImage, new Rectangle(24, 14, 52, 52));
        }

        using (var titleFont = new Font("Georgia", 20f, FontStyle.Bold))
        using (var goldBrush = new SolidBrush(Color.FromArgb(242, 198, 102)))
        using (var shadowBrush = new SolidBrush(Color.FromArgb(180, 0, 0, 0)))
        {
            g.DrawString("MU CHRONOS", titleFont, shadowBrush, 88, 19);
            g.DrawString("MU CHRONOS", titleFont, goldBrush, 86, 17);
        }

        using (var subFont = new Font("Segoe UI", 9f, FontStyle.Regular))
        using (var mutedBrush = new SolidBrush(Color.FromArgb(196, 190, 176)))
        {
            g.DrawString($"Season 6 Episode 3  •  Slow 3x / 2x Master  •  Sin Resets  •  {this._versionTag}", subFont, mutedBrush, 88, 51);
        }

        // 4. Server Status Pill in top-right (left of minimize)
        var statusRect = new Rectangle(640, 16, 224, 30);
        using (var pillBg = new SolidBrush(Color.FromArgb(190, 12, 14, 22)))
        using (var pillBorder = new Pen(Color.FromArgb(110, 224, 179, 84), 1f))
        {
            g.FillRectangle(pillBg, statusRect);
            g.DrawRectangle(pillBorder, statusRect);
        }

        var dotColor = !this._statusChecked ? Color.Gray
            : this._serverOnline ? Color.FromArgb(58, 210, 122)
            : Color.FromArgb(255, 107, 107);
        using (var dotBrush = new SolidBrush(dotColor))
        {
            g.FillEllipse(dotBrush, 654, 26, 10, 10);
        }

        var statusStr = !this._statusChecked ? "Verificando servidor..."
            : this._serverOnline ? $"ONLINE  •  {this._totalChars} PJs"
            : "SERVIDOR OFFLINE";
        using (var stFont = new Font("Segoe UI", 8.8f, FontStyle.Bold))
        using (var stBrush = new SolidBrush(Color.FromArgb(236, 232, 224)))
        {
            g.DrawString(statusStr, stFont, stBrush, 672, 23);
        }

        // 5. News & Announcements Glass Panel (bottom-left above progress bar)
        var newsRect = new Rectangle(28, 266, 420, 206);
        using (var glass = new SolidBrush(Color.FromArgb(192, 12, 14, 22)))
        using (var border = new Pen(Color.FromArgb(110, 224, 179, 84), 1f))
        {
            g.FillRectangle(glass, newsRect);
            g.DrawRectangle(border, newsRect);
        }

        using (var nhFont = new Font("Georgia", 10.5f, FontStyle.Bold))
        using (var nhBrush = new SolidBrush(Color.FromArgb(236, 194, 100)))
        {
            g.DrawString("NOTICIAS Y NOVEDADES", nhFont, nhBrush, 42, 278);
        }

        using (var divPen = new Pen(Color.FromArgb(70, 224, 179, 84), 1f))
        {
            g.DrawLine(divPen, 42, 304, 434, 304);
        }

        int ny = 312;
        using var tagFont = new Font("Segoe UI", 7.2f, FontStyle.Bold);
        using var ntFont = new Font("Segoe UI", 9.2f, FontStyle.Bold);
        using var nsFont = new Font("Segoe UI", 8.2f);
        using var tagBrush = new SolidBrush(Color.FromArgb(224, 179, 84));
        using var ntBrush = new SolidBrush(Color.FromArgb(242, 238, 230));
        using var nsBrush = new SolidBrush(Color.FromArgb(172, 168, 160));

        var itemsToDraw = this._news.Count > 0
            ? this._news.Take(3).ToList()
            : [new NewsItem { Date = "INFO", Title = "MU Chronos Season 6 Episode 3", Summary = "Modalidad Slow 3x/2x • Max Lv 400 + 300 Master Level." }];

        foreach (var item in itemsToDraw)
        {
            g.DrawString($"[{item.Date}]  {item.Title}", ntFont, ntBrush, new RectangleF(42, ny, 392, 20));
            g.DrawString(item.Summary, nsFont, nsBrush, new RectangleF(42, ny + 18, 392, 30));
            ny += 52;
        }

        // 6. Patch status & percentage above progress bar
        using (var pFont = new Font("Segoe UI", 9f, FontStyle.Bold))
        using (var pBrush = new SolidBrush(Color.FromArgb(230, 226, 218)))
        using (var pctBrush = new SolidBrush(Color.FromArgb(242, 198, 102)))
        {
            g.DrawString(this._patchStatus, pFont, pBrush, 28, 500);
            var pctSize = g.MeasureString(this._percentText, pFont);
            g.DrawString(this._percentText, pFont, pctBrush, 724 - pctSize.Width, 500);
        }

        // 7. Outer gold frame
        using var framePen = new Pen(Color.FromArgb(155, 224, 179, 84), 1.5f);
        g.DrawRectangle(framePen, 1, 1, this.Width - 2, this.Height - 2);
    }

    private async Task CheckAndApplyPatchesAsync()
    {
        this._isUpdating = true;
        this._playButton.Enabled = false;
        this._verifyButton.Enabled = false;
        this._patchStatus = "Verificando actualizaciones y archivos...";
        this._percentText = "0%";
        this._progressBar.Percent = 0;
        this.Invalidate();

        try
        {
            var manifest = await this._http.GetFromJsonAsync<LauncherManifest>($"{BaseUrl}/api/launcher/manifest");
            if (manifest is not null)
            {
                this._connectHost = manifest.ConnectHost;
                this._connectPort = manifest.ConnectPort;
                this._serverOnline = manifest.Online;
                this._statusChecked = true;
                this._totalChars = manifest.TotalCharacters;
                this._versionTag = string.IsNullOrWhiteSpace(manifest.Version) ? "v1.0" : manifest.Version;
                this._news = manifest.News ?? [];
                this.Invalidate();

                var baseDir = AppContext.BaseDirectory;
                var toDownload = new List<PatchFile>();

                foreach (var file in manifest.Files)
                {
                    var localPath = Path.GetFullPath(Path.Combine(baseDir, file.Path.Replace('/', Path.DirectorySeparatorChar)));
                    if (!localPath.StartsWith(Path.GetFullPath(baseDir), StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (!File.Exists(localPath) || !string.Equals(ComputeSha256(localPath), file.Sha256, StringComparison.OrdinalIgnoreCase))
                    {
                        toDownload.Add(file);
                    }
                }

                if (toDownload.Count == 0)
                {
                    this._progressBar.Percent = 100;
                    this._percentText = "100%";
                    this._patchStatus = "Cliente actualizado y listo para jugar.";
                }
                else
                {
                    long totalBytes = Math.Max(1, toDownload.Sum(f => f.Size));
                    long downloadedTotal = 0;

                    for (int i = 0; i < toDownload.Count; i++)
                    {
                        var file = toDownload[i];
                        this._patchStatus = $"Descargando ({i + 1}/{toDownload.Count}): {file.Path}";
                        this.Invalidate();

                        var targetPath = Path.GetFullPath(Path.Combine(baseDir, file.Path.Replace('/', Path.DirectorySeparatorChar)));
                        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);

                        using var resp = await this._http.GetAsync($"{BaseUrl}{file.Url}", HttpCompletionOption.ResponseHeadersRead);
                        resp.EnsureSuccessStatusCode();
                        await using var src = await resp.Content.ReadAsStreamAsync();
                        var tmpPath = targetPath + ".tmp";
                        await using (var dst = File.Create(tmpPath))
                        {
                            var buffer = new byte[32768];
                            int read;
                            while ((read = await src.ReadAsync(buffer)) > 0)
                            {
                                await dst.WriteAsync(buffer.AsMemory(0, read));
                                downloadedTotal += read;
                                var pct = Math.Min(100.0, (downloadedTotal / (double)totalBytes) * 100.0);
                                this._progressBar.Percent = pct;
                                this._percentText = $"{pct:0}%";
                                this.Invalidate(new Rectangle(28, 498, 700, 26));
                            }
                        }

                        File.Move(tmpPath, targetPath, overwrite: true);
                    }

                    this._progressBar.Percent = 100;
                    this._percentText = "100%";
                    this._patchStatus = $"¡Actualización completada ({toDownload.Count} archivo(s))!";
                }
            }
        }
        catch (Exception ex)
        {
            this._statusChecked = true;
            this._serverOnline = false;
            this._progressBar.Percent = 100;
            this._percentText = "—";
            this._patchStatus = $"Modo offline: no se pudo consultar parches ({ex.Message}).";
        }
        finally
        {
            this._isUpdating = false;
            this._playButton.Enabled = true;
            this._verifyButton.Enabled = true;
            this.Invalidate();
        }
    }

    private static string ComputeSha256(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static Image? LoadEmbeddedImage(string fileName)
    {
        var asm = Assembly.GetExecutingAssembly();
        var resName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith(fileName, StringComparison.OrdinalIgnoreCase));
        if (resName is null) return null;
        using var stream = asm.GetManifestResourceStream(resName);
        return stream is null ? null : Image.FromStream(stream);
    }

    private static Icon? LoadEmbeddedIcon(string fileName)
    {
        var asm = Assembly.GetExecutingAssembly();
        var resName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith(fileName, StringComparison.OrdinalIgnoreCase));
        if (resName is null) return null;
        using var stream = asm.GetManifestResourceStream(resName);
        return stream is null ? null : new Icon(stream);
    }

    private void LaunchGame()
    {
        var mainExe = Path.Combine(AppContext.BaseDirectory, "Main.exe");
        if (!File.Exists(mainExe))
        {
            MessageBox.Show("No se encontró Main.exe en la carpeta del cliente.", "MU Chronos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = mainExe,
            Arguments = $"connect /u{this._connectHost} /p{this._connectPort}",
            WorkingDirectory = AppContext.BaseDirectory,
        });
        this.Close();
    }
}
