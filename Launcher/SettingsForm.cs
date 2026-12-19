using System.Drawing;
using System.Drawing.Drawing2D;

namespace MuChronosLauncher;

internal sealed class SettingsForm : Form
{
    private readonly ComboBox _resolutionBox;
    private readonly ComboBox _modeBox;
    private readonly ComboBox _localeBox;
    private readonly ComboBox _lookBox;
    private readonly TrackBar _soundTrack;
    private readonly TrackBar _musicTrack;
    private readonly CheckBox _vsyncCheck;
    private readonly Label _soundVal;
    private readonly Label _musicVal;

    private static readonly string[] Resolutions =
    [
        "800x600",
        "1024x768",
        "1280x720",
        "1280x800",
        "1366x768",
        "1600x900",
        "1920x1080",
    ];

    public SettingsForm()
    {
        this.Text = "Configuración — MU Chronos";
        this.ClientSize = new Size(440, 420);
        this.FormBorderStyle = FormBorderStyle.None;
        this.StartPosition = FormStartPosition.CenterParent;
        this.BackColor = Color.FromArgb(14, 15, 22);
        this.ForeColor = Color.FromArgb(236, 233, 226);
        this.DoubleBuffered = true;

        var title = new Label
        {
            Text = "CONFIGURACIÓN DEL CLIENTE",
            Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(224, 179, 84),
            Location = new Point(24, 20),
            AutoSize = true,
        };

        var closeBtn = new Button
        {
            Text = "✕",
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Location = new Point(394, 14),
            Size = new Size(32, 28),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.Transparent,
            ForeColor = Color.FromArgb(180, 175, 165),
            Cursor = Cursors.Hand,
        };
        closeBtn.FlatAppearance.BorderSize = 0;
        closeBtn.Click += (_, _) => this.Close();

        int y = 66;
        this.AddFieldLabel("Resolución de pantalla", 24, y);
        this._resolutionBox = this.CreateCombo(200, y - 3, 212, Resolutions);

        y += 42;
        this.AddFieldLabel("Modo de ventana", 24, y);
        this._modeBox = this.CreateCombo(200, y - 3, 212, ["Windowed", "Fullscreen"]);

        y += 42;
        this.AddFieldLabel("Idioma de interfaz", 24, y);
        this._localeBox = this.CreateCombo(200, y - 3, 212, ["es", "en", "pt"]);

        y += 42;
        this.AddFieldLabel("Estilo gráfico", 24, y);
        this._lookBox = this.CreateCombo(200, y - 3, 212, ["Classic", "Enhanced"]);

        y += 46;
        this.AddFieldLabel("Volumen de efectos", 24, y);
        this._soundTrack = this.CreateSlider(200, y - 5, 175);
        this._soundVal = this.AddFieldLabel("5", 385, y);
        this._soundTrack.ValueChanged += (_, _) => this._soundVal.Text = this._soundTrack.Value.ToString();

        y += 42;
        this.AddFieldLabel("Volumen de música", 24, y);
        this._musicTrack = this.CreateSlider(200, y - 5, 175);
        this._musicVal = this.AddFieldLabel("5", 385, y);
        this._musicTrack.ValueChanged += (_, _) => this._musicVal.Text = this._musicTrack.Value.ToString();

        y += 42;
        this._vsyncCheck = new CheckBox
        {
            Text = "Activar VSync (sincronización vertical)",
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = Color.FromArgb(220, 216, 208),
            Location = new Point(24, y),
            AutoSize = true,
            Checked = true,
        };

        var saveBtn = new Button
        {
            Text = "GUARDAR CAMBIOS",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Location = new Point(24, 360),
            Size = new Size(240, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(214, 166, 68),
            ForeColor = Color.FromArgb(18, 14, 6),
            Cursor = Cursors.Hand,
        };
        saveBtn.FlatAppearance.BorderSize = 0;
        saveBtn.Click += (_, _) =>
        {
            this.SaveConfig();
            this.DialogResult = DialogResult.OK;
            this.Close();
        };

        var cancelBtn = new Button
        {
            Text = "Cancelar",
            Font = new Font("Segoe UI", 9.5f),
            Location = new Point(276, 360),
            Size = new Size(136, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(28, 31, 44),
            ForeColor = Color.FromArgb(220, 216, 208),
            Cursor = Cursors.Hand,
        };
        cancelBtn.FlatAppearance.BorderColor = Color.FromArgb(95, 76, 38);
        cancelBtn.Click += (_, _) => this.Close();

        this.Controls.AddRange([title, closeBtn, this._resolutionBox, this._modeBox, this._localeBox, this._lookBox, this._soundTrack, this._musicTrack, this._vsyncCheck, saveBtn, cancelBtn]);
        this.LoadConfig();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(Color.FromArgb(145, 114, 54), 1.5f);
        e.Graphics.DrawRectangle(pen, 1, 1, this.Width - 2, this.Height - 2);
        using var linePen = new Pen(Color.FromArgb(65, 224, 179, 84), 1f);
        e.Graphics.DrawLine(linePen, 24, 52, this.Width - 24, 52);
    }

    private Label AddFieldLabel(string text, int x, int y)
    {
        var lbl = new Label
        {
            Text = text,
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = Color.FromArgb(186, 182, 174),
            Location = new Point(x, y),
            AutoSize = true,
        };
        this.Controls.Add(lbl);
        return lbl;
    }

    private ComboBox CreateCombo(int x, int y, int width, string[] items)
    {
        var cb = new ComboBox
        {
            Location = new Point(x, y),
            Size = new Size(width, 28),
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(24, 27, 38),
            ForeColor = Color.FromArgb(240, 236, 228),
            Font = new Font("Segoe UI", 9.5f),
        };
        cb.Items.AddRange(items);
        cb.SelectedIndex = 0;
        return cb;
    }

    private TrackBar CreateSlider(int x, int y, int width)
    {
        return new TrackBar
        {
            Location = new Point(x, y),
            Size = new Size(width, 32),
            Minimum = 0,
            Maximum = 10,
            TickFrequency = 1,
            Value = 5,
            BackColor = Color.FromArgb(14, 15, 22),
        };
    }

    private static string GetConfigPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "MuMain", "MuChronos", "config.ini");
    }

    private static string GetTemplatePath() => Path.Combine(AppContext.BaseDirectory, "config.ini.template");

    private void LoadConfig()
    {
        var path = File.Exists(GetConfigPath()) ? GetConfigPath() : GetTemplatePath();
        if (!File.Exists(path))
        {
            this._resolutionBox.SelectedItem = "1024x768";
            this._modeBox.SelectedItem = "Windowed";
            this._localeBox.SelectedItem = "es";
            this._lookBox.SelectedItem = "Classic";
            return;
        }

        var map = ReadIni(path);
        var res = $"{GetVal(map, "Window", "Width", "1024")}x{GetVal(map, "Window", "Height", "768")}";
        this._resolutionBox.SelectedItem = Resolutions.Contains(res) ? res : "1024x768";
        var mode = GetVal(map, "Window", "Mode", "Windowed");
        this._modeBox.SelectedItem = mode.Equals("Fullscreen", StringComparison.OrdinalIgnoreCase) ? "Fullscreen" : "Windowed";
        var loc = GetVal(map, "UI", "Locale", "es");
        this._localeBox.SelectedItem = this._localeBox.Items.Contains(loc) ? loc : "es";
        var look = GetVal(map, "Render", "Look", "Classic");
        this._lookBox.SelectedItem = look.Equals("Enhanced", StringComparison.OrdinalIgnoreCase) ? "Enhanced" : "Classic";

        if (int.TryParse(GetVal(map, "Audio", "SoundVolume", "5"), out var sv))
        {
            this._soundTrack.Value = Math.Clamp(sv, 0, 10);
        }

        if (int.TryParse(GetVal(map, "Audio", "MusicVolume", "5"), out var mv))
        {
            this._musicTrack.Value = Math.Clamp(mv, 0, 10);
        }

        this._vsyncCheck.Checked = GetVal(map, "Render", "VSync", "1") != "0";
    }

    private void SaveConfig()
    {
        var target = GetConfigPath();
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var source = File.Exists(target) ? target : GetTemplatePath();
        var lines = File.Exists(source) ? File.ReadAllLines(source).ToList() : [];

        var resParts = (this._resolutionBox.SelectedItem?.ToString() ?? "1024x768").Split('x');
        SetIniValue(lines, "Window", "Width", resParts[0]);
        SetIniValue(lines, "Window", "Height", resParts[1]);
        SetIniValue(lines, "Window", "Mode", this._modeBox.SelectedItem?.ToString() ?? "Windowed");
        SetIniValue(lines, "UI", "Locale", this._localeBox.SelectedItem?.ToString() ?? "es");
        SetIniValue(lines, "Render", "Look", this._lookBox.SelectedItem?.ToString() ?? "Classic");
        SetIniValue(lines, "Render", "VSync", this._vsyncCheck.Checked ? "1" : "0");
        SetIniValue(lines, "Audio", "SoundVolume", this._soundTrack.Value.ToString());
        SetIniValue(lines, "Audio", "MusicVolume", this._musicTrack.Value.ToString());

        File.WriteAllLines(target, lines);
    }

    private static Dictionary<string, Dictionary<string, string>> ReadIni(string path)
    {
        var result = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        var section = string.Empty;
        foreach (var raw in File.ReadAllLines(path))
        {
            var line = raw.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith(';'))
            {
                continue;
            }

            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                section = line[1..^1].Trim();
                result.TryAdd(section, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
            }
            else if (line.Contains('='))
            {
                var idx = line.IndexOf('=');
                var k = line[..idx].Trim();
                var v = line[(idx + 1)..].Trim();
                if (!result.ContainsKey(section))
                {
                    result[section] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                }

                result[section][k] = v;
            }
        }

        return result;
    }

    private static string GetVal(Dictionary<string, Dictionary<string, string>> map, string section, string key, string fallback)
        => map.TryGetValue(section, out var sec) && sec.TryGetValue(key, out var val) && !string.IsNullOrEmpty(val) ? val : fallback;

    private static void SetIniValue(List<string> lines, string section, string key, string value)
    {
        var header = $"[{section}]";
        int secIdx = lines.FindIndex(l => l.Trim().Equals(header, StringComparison.OrdinalIgnoreCase));
        if (secIdx < 0)
        {
            lines.Add(header);
            lines.Add($"{key}={value}");
            return;
        }

        for (int i = secIdx + 1; i < lines.Count; i++)
        {
            var t = lines[i].Trim();
            if (t.StartsWith('[') && t.EndsWith(']'))
            {
                lines.Insert(i, $"{key}={value}");
                return;
            }

            if (t.StartsWith(key + "=", StringComparison.OrdinalIgnoreCase))
            {
                lines[i] = $"{key}={value}";
                return;
            }
        }

        lines.Add($"{key}={value}");
    }
}
