using System.Net;
using System.Text.RegularExpressions;
using KapsulMektup.Tests.Support;
using Microsoft.AspNetCore.Mvc.Testing;

namespace KapsulMektup.Tests.Integration;

public partial class PageTests
{
    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryTokenPattern();

    private static async Task<string> GetAntiforgeryTokenAsync(HttpClient client)
    {
        var html = await client.GetStringAsync("/");
        var match = AntiforgeryTokenPattern().Match(html);
        Assert.True(match.Success, "Form doğrulama anahtarı bulunamadı.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static Dictionary<string, string> FormData(string token, string unlockAtLocal) => new()
    {
        ["__RequestVerificationToken"] = token,
        ["SenderName"] = "Emir",
        ["Title"] = "Sınav sonrası",
        ["Body"] = "Umarım finaller iyi geçmiştir.",
        ["UnlockAtLocal"] = unlockAtLocal,
        ["RecipientEmail"] = string.Empty,
    };

    [Fact]
    public async Task HomePage_ShowsLetterForm()
    {
        using var factory = new KapsulWebFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Mektubu kilitle", html);
        Assert.Contains("name=\"UnlockAtLocal\"", html);
    }

    [Fact]
    public async Task SubmittingForm_CreatesLetterAndShowsLockedPage()
    {
        using var factory = new KapsulWebFactory();
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var token = await GetAntiforgeryTokenAsync(client);

        var post = await client.PostAsync("/", new FormUrlEncodedContent(FormData(token, "2026-12-27T15:00")));

        Assert.Equal(HttpStatusCode.Redirect, post.StatusCode);
        var createdPath = post.Headers.Location!.OriginalString;
        Assert.StartsWith("/olusturuldu/", createdPath);

        var createdHtml = await client.GetStringAsync(createdPath);
        Assert.Contains("Mektubun kilitlendi", createdHtml);

        var letterId = createdPath["/olusturuldu/".Length..];
        var letterPage = await client.GetAsync($"/m/{letterId}");
        var letterHtml = await letterPage.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Locked, letterPage.StatusCode);
        Assert.Contains("henüz kilitli", letterHtml);
        Assert.DoesNotContain("finaller", letterHtml);
    }

    [Fact]
    public async Task LetterPage_AfterUnlock_ShowsLetterBody()
    {
        using var factory = new KapsulWebFactory();
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var token = await GetAntiforgeryTokenAsync(client);
        var post = await client.PostAsync("/", new FormUrlEncodedContent(FormData(token, "2026-12-26T16:00")));
        var letterId = post.Headers.Location!.OriginalString["/olusturuldu/".Length..];

        factory.Time.Advance(TimeSpan.FromHours(2));
        var letterPage = await client.GetAsync($"/m/{letterId}");

        Assert.Equal(HttpStatusCode.OK, letterPage.StatusCode);
        Assert.Contains("Umarım finaller iyi geçmiştir.", await letterPage.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task SubmittingForm_WithPastDate_ShowsValidationError()
    {
        using var factory = new KapsulWebFactory();
        var client = factory.CreateClient();
        var token = await GetAntiforgeryTokenAsync(client);

        var post = await client.PostAsync("/", new FormUrlEncodedContent(FormData(token, "2026-12-26T10:00")));
        var html = await post.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, post.StatusCode);
        Assert.Contains("en az 1 dakika sonra", html);
    }

    [Fact]
    public async Task UnknownLetter_Returns404Page()
    {
        using var factory = new KapsulWebFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync($"/m/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("bulunamadı", await response.Content.ReadAsStringAsync());
    }
}
