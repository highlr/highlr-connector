using System.Net;
using System.Net.Sockets;
using Xunit;

namespace Highlr.Tests;

public sealed class WayBackTests : IDisposable
{
    private readonly WayBack wayBack = new(new Site(new Uri("https://clips.example.com")));
    private readonly HttpClient browser = new(new HttpClientHandler { AllowAutoRedirect = false });
    private readonly List<string> words = [];

    public WayBackTests() => wayBack.Connected += words.Add;

    public void Dispose()
    {
        browser.Dispose();
        wayBack.Dispose();
    }

    private async Task<(HttpStatusCode Status, string? GoesOn)> OpenAsync(string path)
    {
        using var answer = await browser.GetAsync($"http://127.0.0.1:{wayBack.Port}{path}", TestContext.Current.CancellationToken);
        return (answer.StatusCode, answer.Headers.Location?.AbsoluteUri);
    }

    [Fact]
    public async Task ABrowserThatComesBackBringsTheWordAndGoesOnToTheSite()
    {
        using var unused = new TcpClient(); // a line a browser opens ahead, and leaves
        await unused.ConnectAsync(IPAddress.Loopback, wayBack.Port, TestContext.Current.CancellationToken);
        Assert.Equal((HttpStatusCode.Found, "https://clips.example.com/connected/x-1"), await OpenAsync("/?connected=a-b_c%26d&page=%2Fconnected%2Fx-1"));
        Assert.Equal(["a-b_c&d"], words);
    }

    [Fact]
    public async Task WithoutALoginTheSiteSaysWhy()
    {
        Assert.Equal((HttpStatusCode.Found, "https://clips.example.com/connected/y?z=1"), await OpenAsync("/?refused=YouTube%3A+no&page=%2Fconnected%2Fy%3Fz%3D1"));
        Assert.Empty(words);
    }

    [Theory]
    [InlineData("/favicon.ico")]
    [InlineData("/?refused=no")]
    [InlineData("/?page=https%3A%2F%2Fevil.example.com%2F")]
    [InlineData("/?page=%2F%2Fevil.example.com%2F")]
    public async Task ItSendsABrowserNowhereElse(string path) => Assert.Equal((HttpStatusCode.NotFound, null), await OpenAsync(path));
}
