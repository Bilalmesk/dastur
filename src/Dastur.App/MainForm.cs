using System.Text.Json;
using Dastur.Core.Library;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Dastur.App;

/// <summary>
/// The window: one WebView2 filling the frame, rendering the interface from ui/, talking to <see cref="UiBridge"/>
/// over postMessage. Frameless chrome is drawn by the page, so the app looks the same in both languages.
/// </summary>
public sealed class MainForm : Form
{
    private readonly WebView2 _web = new();
    private readonly UiBridge _bridge;
    private readonly SkillLibrary _library;
    private readonly string? _captureTo;
    private bool _captured;

    /// <summary>Raised once the page has drawn and its picture has been written, for the Windows run that proves it.</summary>
    public event Action<string>? Captured;

    /// <summary>How many cards the page drew, read from the page itself rather than assumed.</summary>
    public int? CardCount { get; private set; }

    public MainForm(SkillLibrary library, string? captureTo = null)
    {
        _library = library;
        _bridge = new UiBridge(library);
        _captureTo = captureTo;

        Text = "Dastur";
        Width = 1440;
        Height = 900;
        MinimumSize = new Size(1040, 680);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(0xF5, 0xF2, 0xEC);

        _web.Dock = DockStyle.Fill;
        Controls.Add(_web);

        Load += async (_, _) => await StartAsync();
    }

    private async Task StartAsync()
    {
        var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dastur", "webview");
        Directory.CreateDirectory(dataDir);
        var environment = await CoreWebView2Environment.CreateAsync(null, dataDir);

        await _web.EnsureCoreWebView2Async(environment);
        _web.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
        _web.CoreWebView2.Settings.IsStatusBarEnabled = false;
        _web.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = false;

        // The page is served from disk under its own origin, so it can use modules and fetch without a server.
        var ui = Path.Combine(AppContext.BaseDirectory, "ui");
        _web.CoreWebView2.SetVirtualHostNameToFolderMapping("dastur.local", ui, CoreWebView2HostResourceAccessKind.Allow);

        _web.CoreWebView2.WebMessageReceived += OnMessage;
        _web.CoreWebView2.Navigate("https://dastur.local/index.html");
    }

    private void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        string type;
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            type = doc.RootElement.TryGetProperty("type", out var t) ? t.GetString() ?? "" : "";
        }
        catch (JsonException)
        {
            return;
        }

        switch (type)
        {
            case "state":
                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                if (_captureTo is not null && !_captured)
                {
                    _captured = true;
                    // The page has just been handed its data; give it a frame to draw before taking the picture.
                    var timer = new System.Windows.Forms.Timer { Interval = 800 };
                    timer.Tick += async (_, _) =>
                    {
                        timer.Stop();
                        timer.Dispose();
                        await CaptureAsync(_captureTo);
                    };
                    timer.Start();
                }
                break;

            case "open-library":
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = Path.GetFullPath(_library.Root),
                    UseShellExecute = true,
                });
                break;
        }
    }

    private async Task CaptureAsync(string path)
    {
        try
        {
            var count = await _web.CoreWebView2.ExecuteScriptAsync("document.querySelectorAll('.card').length");
            if (int.TryParse(count, out var cards)) CardCount = cards;

            using var stream = new MemoryStream();
            await _web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, stream);
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(path, stream.ToArray());
            Captured?.Invoke(path);
        }
        catch (Exception ex)
        {
            File.WriteAllText(path + ".error.txt", ex.ToString());
            Captured?.Invoke(path + ".error.txt");
        }
    }

    private void Post(object payload) =>
        _web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(payload));
}
