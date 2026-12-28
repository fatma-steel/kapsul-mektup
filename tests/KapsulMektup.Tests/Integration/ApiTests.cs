using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using KapsulMektup.Models;
using KapsulMektup.Tests.Support;

namespace KapsulMektup.Tests.Integration;

public class ApiTests
{
    private static object LetterPayload(DateTimeOffset unlockAt, string title = "Gelecekteki bana", string? email = "alici@example.com") => new
    {
        senderName = "Fatma",
        recipientEmail = email,
        title,
        body = "Bu mektubu bir yıl önce yazdım.",
        unlockAt,
    };

    [Fact]
    public async Task Health_ReturnsHealthy()
    {
        using var factory = new KapsulWebFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PostLetter_WithValidData_Returns201AndLetterIsLocked()
    {
        using var factory = new KapsulWebFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/letters", LetterPayload(TestClock.Start.AddDays(7)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<LetterCreatedResponse>();
        Assert.NotNull(created);
        Assert.Equal($"/api/letters/{created.Id}", response.Headers.Location?.OriginalString);
        Assert.EndsWith($"/m/{created.Id}", created.Url);

        var getResponse = await client.GetAsync($"/api/letters/{created.Id}");

        Assert.Equal(HttpStatusCode.Locked, getResponse.StatusCode);
        var locked = await getResponse.Content.ReadFromJsonAsync<LockedLetterResponse>();
        Assert.NotNull(locked);
        Assert.Equal("locked", locked.Status);
        Assert.Equal((long)TimeSpan.FromDays(7).TotalSeconds, locked.RemainingSeconds);
        Assert.DoesNotContain("bir yıl önce", await getResponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetLetter_AfterUnlockTime_ReturnsBody()
    {
        using var factory = new KapsulWebFactory();
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/letters", LetterPayload(TestClock.Start.AddMinutes(5)));
        var created = await response.Content.ReadFromJsonAsync<LetterCreatedResponse>();

        factory.Time.Advance(TimeSpan.FromMinutes(5));
        var getResponse = await client.GetAsync($"/api/letters/{created!.Id}");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var open = await getResponse.Content.ReadFromJsonAsync<OpenLetterResponse>();
        Assert.NotNull(open);
        Assert.Equal("open", open.Status);
        Assert.Equal("Bu mektubu bir yıl önce yazdım.", open.Body);
    }

    [Fact]
    public async Task PostLetter_WithPastUnlockTime_Returns400WithUnlockAtError()
    {
        using var factory = new KapsulWebFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/letters", LetterPayload(TestClock.Start.AddDays(-1)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty("UnlockAt", out _));
    }

    [Fact]
    public async Task PostLetter_WithoutTitle_Returns400()
    {
        using var factory = new KapsulWebFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/letters", LetterPayload(TestClock.Start.AddDays(1), title: ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostLetter_WithInvalidEmail_Returns400()
    {
        using var factory = new KapsulWebFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/letters", LetterPayload(TestClock.Start.AddDays(1), email: "mail-degil"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetLetter_WithUnknownId_Returns404()
    {
        using var factory = new KapsulWebFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync($"/api/letters/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RunDeliveries_WithoutSecret_Returns401()
    {
        using var factory = new KapsulWebFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsync("/api/deliveries/run", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RunDeliveries_WithSecret_SendsEmailForUnlockedLetters()
    {
        using var factory = new KapsulWebFactory();
        var client = factory.CreateClient();
        await client.PostAsJsonAsync("/api/letters", LetterPayload(TestClock.Start.AddMinutes(10)));
        await client.PostAsJsonAsync("/api/letters", LetterPayload(TestClock.Start.AddDays(30), title: "Uzak gelecek"));
        factory.Time.Advance(TimeSpan.FromMinutes(15));

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/deliveries/run");
        request.Headers.Add("X-Cron-Secret", KapsulWebFactory.CronSecret);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<DeliveryRunResponse>();
        Assert.Equal(1, result!.Sent);
        var email = Assert.Single(factory.Emails.Sent);
        Assert.Equal("alici@example.com", email.To);
        Assert.Contains("Gelecekteki bana", email.Subject);
    }
}
