using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Xunit;

namespace Highlr.Tests;

/// <summary>The player's camera in a page: in a browser without a window, which makes one up.</summary>
public sealed class MirrorTests : IDisposable
{
    private const string NotAllowed = "NotAllowedError";
    private const string Page = """
        <!doctype html><script>
        const films = [], state = () => films.at(-1).getTracks()[0].readyState;
        const ask = (what) => navigator.mediaDevices.getUserMedia(what).then((film) => { films.push(film); return state(); }, (error) => error.name);
        </script>
        """;

    private static readonly nint Nowhere = -3; // HWND_MESSAGE: the parent of windows that are never seen

    private readonly Scratch scratch = new();

    public void Dispose() => scratch.Dispose();

    [Fact]
    public async Task APageHasItFromAYesUntilItIsTakenBack()
    {
        scratch.Write("site/index.html", Page);
        await InABrowserAsync(async browser =>
        {
            var mirror = new Mirror(PageSays.Site, browser);
            browser.PermissionRequested += mirror.Permit;
            Task<string> AsksAsync(string what) => EvaluateAsync(browser, $"ask({what})");
            const string Camera = "{video: true}", Microphone = "{audio: true}";

            await GoAsync(browser, PageSays.Site.Address);
            Assert.Equal(NotAllowed, await AsksAsync(Camera));
            Assert.False(await mirror.OpenAsync(Task.FromResult(false)));
            Assert.Equal(NotAllowed, await AsksAsync(Camera));

            Assert.True(await mirror.OpenAsync(Task.FromResult(true)));
            Assert.Equal(("live", "live"), (await AsksAsync(Camera), await AsksAsync(Camera))); // it looks for the right one
            Assert.Equal(NotAllowed, await AsksAsync(Microphone));

            await AsksAsync(Camera);
            mirror.Close(); // the page doesn't let go of it by itself
            var film = "live";
            for (var i = 0; i < 50 && film == "live"; i++)
            {
                await Task.Delay(100, TestContext.Current.CancellationToken);
                film = await EvaluateAsync(browser, "state()");
            }

            Assert.Equal(("ended", NotAllowed), (film, await AsksAsync(Camera)));

            var says = new TaskCompletionSource<bool>();
            var open = mirror.OpenAsync(says.Task);
            mirror.Close(); // the box in the page, while they're still asked
            says.SetResult(true);
            Assert.False(await open);
            Assert.Equal(NotAllowed, await AsksAsync(Camera));

            await GoAsync(browser, new Uri("https://elsewhere.example"));
            Assert.True(await mirror.OpenAsync(Task.FromResult(true)));
            Assert.Equal(NotAllowed, await AsksAsync(Camera)); // another site's page
        });
    }

    private static async Task GoAsync(CoreWebView2 browser, Uri site)
    {
        var there = new TaskCompletionSource();
        void Arrived(object? sender, object arrived) => there.TrySetResult();
        browser.NavigationCompleted += Arrived;
        browser.Navigate(new Uri(site, "/index.html").AbsoluteUri);
        await there.Task;
        browser.NavigationCompleted -= Arrived;
    }

    private static async Task<string> EvaluateAsync(CoreWebView2 browser, string what)
    {
        var said = await browser.CallDevToolsProtocolMethodAsync("Runtime.evaluate", JsonSerializer.Serialize(new { expression = what, awaitPromise = true }));
        return JsonDocument.Parse(said).RootElement.GetProperty("result").GetProperty("value").GetString()!;
    }

    /// <summary>Both sites come from the same folder, and nothing from the internet.</summary>
    private async Task InABrowserAsync(Func<CoreWebView2, Task> act)
    {
        var done = new TaskCompletionSource();
        var desktop = new Thread(() =>
        {
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            _ = RunAsync();
            Application.Run();
        });
        desktop.SetApartmentState(ApartmentState.STA);
        desktop.Start();
        await done.Task.WaitAsync(TimeSpan.FromSeconds(60), TestContext.Current.CancellationToken);

        async Task RunAsync()
        {
            try
            {
                // its made-up camera falls over after a second when it has the graphics card
                var options = new CoreWebView2EnvironmentOptions("--use-fake-device-for-media-stream --disable-gpu --mute-audio");
                var environment = await CoreWebView2Environment.CreateAsync(null, scratch.At("browser"), options);
                var gone = new TaskCompletionSource();
                environment.BrowserProcessExited += (_, _) => gone.TrySetResult();
                var controller = await environment.CreateCoreWebView2ControllerAsync(Nowhere);
                try
                {
                    foreach (var site in new[] { PageSays.Site.Address.Host, "elsewhere.example" })
                    {
                        controller.CoreWebView2.SetVirtualHostNameToFolderMapping(site, scratch.At("site"), CoreWebView2HostResourceAccessKind.DenyCors);
                    }

                    await act(controller.CoreWebView2);
                }
                finally
                {
                    controller.Close();
                    await gone.Task; // its folder can go then
                }

                done.SetResult();
            }
            catch (Exception e)
            {
                done.SetException(e);
            }

            Application.ExitThread();
        }
    }
}
