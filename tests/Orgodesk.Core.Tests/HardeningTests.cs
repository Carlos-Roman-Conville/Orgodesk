using System.Net;
using Orgodesk.Core.Updates;
using Xunit;

namespace Orgodesk.Core.Tests;

/// <summary>L1: the update link must point at the seller's own host.</summary>
public sealed class UpdateLinkHostTests
{
    private static readonly Version Current = new(1, 0, 0);
    private const string UpdateUrl = "https://updates.example.com/v.json";
    private const string BuyUrl = "https://seller.gumroad.com/l/orgodesk";
    private static string Json(string url) => "{\"version\":\"2.0.0\",\"url\":\"" + url + "\"}";

    [Theory]
    [InlineData("https://updates.example.com/download")]
    [InlineData("https://seller.gumroad.com/l/orgodesk")]
    [InlineData("https://UPDATES.example.com/download")]
    public void LinkOnTrustedHost_IsReported(string link) =>
        Assert.NotNull(UpdateChecker.Parse(Json(link), Current, UpdateUrl, BuyUrl));

    [Theory]
    [InlineData("https://evil.example.net/orgodesk.exe")]
    [InlineData("https://updates.example.com.evil.net/x")]
    [InlineData("https://updates.example.com@evil.net/x")]
    [InlineData("https://example.com/x")]
    public void LinkOnOtherHost_IsNoUpdate(string link) =>
        Assert.Null(UpdateChecker.Parse(Json(link), Current, UpdateUrl, BuyUrl));

    [Fact]
    public void EmptyBuyUrl_TrustsOnlyTheUpdateHost()
    {
        Assert.NotNull(UpdateChecker.Parse(Json("https://updates.example.com/d"), Current, UpdateUrl, ""));
        Assert.Null(UpdateChecker.Parse(Json("https://seller.gumroad.com/l/orgodesk"), Current, UpdateUrl, ""));
    }

    [Fact]
    public void Url_IsTheNormalisedAbsoluteUri()
    {
        var u = UpdateChecker.Parse(Json("https://updates.example.com/a b"), Current, UpdateUrl, BuyUrl);
        Assert.Equal("https://updates.example.com/a%20b", u!.Url);
    }

    private sealed class Stub(string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
    }

    [Fact]
    public async Task Check_RejectsALinkOffTheUpdateAndBuyHosts()
    {
        var bad = await new UpdateChecker(UpdateUrl, new Stub(Json("https://evil.example.net/x.exe")), BuyUrl).CheckAsync(Current);
        Assert.Null(bad);
        var good = await new UpdateChecker(UpdateUrl, new Stub(Json("https://seller.gumroad.com/l/orgodesk")), BuyUrl).CheckAsync(Current);
        Assert.NotNull(good);
    }
}
