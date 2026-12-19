using System.Diagnostics;
using System.Drawing;
using System.Net.Http.Json;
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

    [JsonPropertyName("online")]
    public bool Online { get; set; }

    [JsonPropertyName("connectHost")]
    public string ConnectHost { get; set; } = "207.231.107.185";

    [JsonPropertyName("connectPort")]
    public int ConnectPort { get; set; } = 44406;

    [JsonPropertyName("files")]
    public List<PatchFile> Files { get; set; } = [];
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

internal sealed class LauncherForm : Form
{
    private const string BaseUrl = "http://207.231.107.185";
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(30) };

    private readonly Label _titleLabel;
    private readonly Label _subLabel;
    private readonly Label _serverStatusLabel;
    private readonly Label _patchStatusLabel;
    private readonly ProgressBar _progressBar;
    private readonly Button _playButton;
    private readonly Button _webButton;

    private string _connectHost = "207.231.107.185";
    private int _connectPort = 44406;

    public LauncherForm()
    {
        this.Text = "MU Chronos Launcher";
        this.ClientSize = new Size(560, 310);
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Color.FromArgb(14, 15, 22);
        this.ForeColor = Color.FromArgb(236, 233, 226);

        var headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 90,
            BackColor = Color.FromArgb(22, 24, 34),
            Padding = new Padding(24, 18, 24, 10),
        };

        this._titleLabel = new Label
        {
            Text = "MU CHRONOS",
            Font = new Font("Segoe UI", 20f, FontStyle.Bold),
            ForeColor = Color.FromArgb(224, 179, 84),
            AutoSize = true,
            Location = new Point(24, 16),
        };

        this._subLabel = new Label
        {
            Text = "Season 6 Episode 3 • Slow 3x/2x • Sin Resets",
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = Color.FromArgb(165, 160, 150),
            AutoSize = true,
            Location = new Point(26, 54),
        };

        this._serverStatusLabel = new Label
        {
            Text = "● Verificando...",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.Gray,
            AutoSize = true,
            Location = new Point(400, 26),
        };

        headerPanel.Controls.Add(this._titleLabel);
        headerPanel.Controls.Add(this._subLabel);
        headerPanel.Controls.Add(this._serverStatusLabel);

        this._patchStatusLabel = new Label
        {
            Text = "Buscando actualizaciones...",
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = Color.FromArgb(215, 212, 205),
            Location = new Point(26, 120),
            Size = new Size(508, 24),
        };

        this._progressBar = new ProgressBar
        {
            Location = new Point(26, 152),
            Size = new Size(508, 24),
            Minimum = 0,
            Maximum = 100,
            Value = 0,
        };

        this._playButton = new Button
        {
            Text = "JUGAR",
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            Location = new Point(26, 212),
            Size = new Size(340, 52),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(224, 179, 84),
            ForeColor = Color.FromArgb(18, 15, 8),
            Enabled = false,
            Cursor = Cursors.Hand,
        };
        this._playButton.FlatAppearance.BorderSize = 0;
        this._playButton.Click += (_, _) => this.LaunchGame();

        this._webButton = new Button
        {
            Text = "Web / Registro",
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Location = new Point(382, 212),
            Size = new Size(152, 52),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(30, 33, 46),
            ForeColor = Color.FromArgb(236, 233, 226),
            Cursor = Cursors.Hand,
        };
        this._webButton.FlatAppearance.BorderColor = Color.FromArgb(140, 110, 52);
        this._webButton.Click += (_, _) => Process.Start(new ProcessStartInfo(BaseUrl) { UseShellExecute = true });

        this.Controls.Add(headerPanel);
        this.Controls.Add(this._patchStatusLabel);
        this.Controls.Add(this._progressBar);
        this.Controls.Add(this._playButton);
        this.Controls.Add(this._webButton);

        this.Shown += async (_, _) => await this.CheckAndApplyPatchesAsync();
    }

    private async Task CheckAndApplyPatchesAsync()
    {
        try
        {
            var manifest = await this._http.GetFromJsonAsync<LauncherManifest>($"{BaseUrl}/api/launcher/manifest");
            if (manifest is not null)
            {
                this._connectHost = manifest.ConnectHost;
                this._connectPort = manifest.ConnectPort;
                this._serverStatusLabel.Text = manifest.Online ? "● Servidor Online" : "● Servidor Offline";
                this._serverStatusLabel.ForeColor = manifest.Online
                    ? Color.FromArgb(58, 210, 122)
                    : Color.FromArgb(255, 107, 107);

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
                    this._progressBar.Value = 100;
                    this._patchStatusLabel.Text = "Cliente actualizado y listo para jugar.";
                }
                else
                {
                    for (int i = 0; i < toDownload.Count; i++)
                    {
                        var file = toDownload[i];
                        this._patchStatusLabel.Text = $"Descargando parche ({i + 1}/{toDownload.Count}): {file.Path}";
                        var targetPath = Path.GetFullPath(Path.Combine(baseDir, file.Path.Replace('/', Path.DirectorySeparatorChar)));
                        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);

                        var bytes = await this._http.GetByteArrayAsync($"{BaseUrl}{file.Url}");
                        await File.WriteAllBytesAsync(targetPath, bytes);
                        this._progressBar.Value = (int)Math.Round(((i + 1) / (double)toDownload.Count) * 100);
                    }

                    this._patchStatusLabel.Text = $"¡Actualización completada ({toDownload.Count} archivo(s))!";
                }
            }
        }
        catch (Exception ex)
        {
            this._serverStatusLabel.Text = "● Sin conexión";
            this._serverStatusLabel.ForeColor = Color.Orange;
            this._patchStatusLabel.Text = $"No se pudo verificar parches ({ex.Message}).";
            this._progressBar.Value = 100;
        }
        finally
        {
            this._playButton.Enabled = true;
        }
    }

    private static string ComputeSha256(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        return Convert.ToHexString(SHA256.HashData(stream));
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
