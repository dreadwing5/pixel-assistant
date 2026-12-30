using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;

namespace PixelAssistant.Voice;

/// <summary>A hidden browser page that holds the microphone and speakers. The browser removes the cat's own voice from the microphone.</summary>
internal sealed class VoicePage(string dataFolder, string? testSpeech)
{
    private const string Site = "cat.example";
    private const nint NoWindow = -3;
    private const int ResourceInUse = unchecked((int)0x800700AA);
    private const int OpenAttempts = 10, OpenRetryMilliseconds = 500;

    private CoreWebView2Controller? browser;

    public event Action<string, JsonElement>? Received;

    /// <summary>Must run on the window's thread, as must <see cref="Send"/>.</summary>
    public async Task OpenAsync()
    {
        if (browser is not null) return;
        var site = Directory.CreateDirectory(Path.Combine(dataFolder, "page")).FullName;
        await using (var from = typeof(VoicePage).Assembly.GetManifestResourceStream("voice.html")!)
        await using (var to = File.Create(Path.Combine(site, "voice.html")))
            await from.CopyToAsync(to);

        var arguments = "--autoplay-policy=no-user-gesture-required";
        if (testSpeech is not null)
            arguments += $" --use-fake-device-for-media-stream --use-file-for-fake-audio-capture=\"{testSpeech}%noloop\"";
        var environment = await CoreWebView2Environment.CreateAsync(null, Path.Combine(dataFolder, "browser"),
            new CoreWebView2EnvironmentOptions(arguments));
        var opened = await CreateAsync(environment);
        opened.Bounds = new Rectangle(0, 0, 1, 1);
        var view = opened.CoreWebView2;
        // NOTE: Browsers give the microphone only to https pages, so the page is served under a made-up https name.
        view.SetVirtualHostNameToFolderMapping(Site, site, CoreWebView2HostResourceAccessKind.Deny);
        view.PermissionRequested += (_, e) => e.State =
            e.PermissionKind == CoreWebView2PermissionKind.Microphone && new Uri(e.Uri).Host == Site
                ? CoreWebView2PermissionState.Allow
                : CoreWebView2PermissionState.Deny;
        view.WebMessageReceived += (_, e) =>
        {
            using var message = JsonDocument.Parse(e.WebMessageAsJson);
            Received?.Invoke(message.RootElement.GetProperty("type").GetString()!, message.RootElement.GetProperty("value").Clone());
        };
        var loaded = new TaskCompletionSource();
        view.NavigationCompleted += (_, _) => loaded.TrySetResult();
        view.Navigate($"https://{Site}/voice.html");
        await loaded.Task;
        browser = opened;
    }

    // NOTE: After a quick restart, the last run's browser may still be closing and holding its folder.
    private static async Task<CoreWebView2Controller> CreateAsync(CoreWebView2Environment environment)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await environment.CreateCoreWebView2ControllerAsync(NoWindow);
            }
            catch (COMException e) when (e.HResult == ResourceInUse && attempt < OpenAttempts)
            {
                await Task.Delay(OpenRetryMilliseconds);
            }
        }
    }

    public void Send(string type, string? value = null) =>
        browser?.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type, value }));

    public void Close() => browser?.Close();
}
