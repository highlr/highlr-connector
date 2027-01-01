using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Web;

namespace Highlr;

/// <summary>
/// Where the player's browser goes after a platform's login: an address on this PC, which only the app listens on. The site sends
/// it there with the word to take the login with. So that's for the app's account, whoever the browser is logged in as. From
/// here it goes on to the page of the site's that says what came of it.
/// </summary>
public sealed class WayBack : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly Site site;

    /// <summary>Listens, on a port that's free.</summary>
    public WayBack(Site site)
    {
        this.site = site;
        listener.Start();
        _ = ListenAsync();
    }

    /// <summary>A browser came back with a login: the word to take it with. Not on the window's thread.</summary>
    public event Action<string>? Connected;

    /// <summary>The port, for the site to send the browser to.</summary>
    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

    /// <inheritdoc/>
    public void Dispose() => listener.Dispose();

    private async Task ListenAsync()
    {
        try
        {
            while (true)
            {
                _ = AnswerAsync(await listener.AcceptTcpClientAsync()); // side by side: a browser opens lines it doesn't use
            }
        }
        catch (Exception e) when (e is SocketException or ObjectDisposedException)
        {
            // the app closes
        }
    }

    private async Task AnswerAsync(TcpClient browser)
    {
        using var line = browser;
        using var soon = new CancellationTokenSource(Patience);
        try
        {
            using var hears = new StreamReader(browser.GetStream(), Encoding.ASCII);
            var asked = await hears.ReadLineAsync(soon.Token) ?? "";
            while (!string.IsNullOrEmpty(await hears.ReadLineAsync(soon.Token)))
            {
                // the rest of what a browser says, all of it before the answer: else it may not show that
            }

            var came = HttpUtility.ParseQueryString(asked.Split(' ') is ["GET", ['/', '?', .. var query], _] ? query : "");
            var goes = Uri.TryCreate(site.Address, came["page"], out var page) && site.Owns(page.AbsoluteUri) ? $"302 Found\r\nLocation: {page.AbsoluteUri}" : "404 Not Found";
            await browser.GetStream().WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {goes}\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"), soon.Token);
            if (came["connected"] is { } word)
            {
                Connected?.Invoke(word);
            }
        }
        catch (Exception e) when (e is IOException or OperationCanceledException)
        {
            // a line that wasn't used, or the browser went away
        }
    }
}
