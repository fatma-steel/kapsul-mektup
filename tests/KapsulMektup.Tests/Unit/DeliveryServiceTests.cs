using KapsulMektup.Models;
using KapsulMektup.Services;
using KapsulMektup.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace KapsulMektup.Tests.Unit;

public sealed class DeliveryServiceTests : IDisposable
{
    private const string BaseUrl = "https://kapsul.example.com";

    private readonly TestDatabase database = new();
    private readonly FakeTimeProvider time = TestClock.Create();
    private readonly FakeEmailSender emails = new();

    private DeliveryService CreateService() =>
        new(database.CreateContext(), emails, time, NullLogger<DeliveryService>.Instance);

    private void Seed(string title, string? email, TimeSpan unlockOffset)
    {
        using var context = database.CreateContext();
        context.Letters.Add(new Letter
        {
            Id = Guid.NewGuid(),
            SenderName = "Fatma",
            RecipientEmail = email,
            Title = title,
            Body = "Gövde",
            CreatedAtUtc = TestClock.Start.UtcDateTime,
            UnlockAtUtc = TestClock.Start.UtcDateTime + unlockOffset,
        });
        context.SaveChanges();
    }

    [Fact]
    public async Task DeliverDueLettersAsync_SendsOnlyUnlockedLettersWithEmail()
    {
        Seed("Açılmış", "a@example.com", TimeSpan.FromHours(1));
        Seed("Hâlâ kilitli", "b@example.com", TimeSpan.FromDays(5));
        Seed("E-postasız", null, TimeSpan.FromHours(1));
        time.Advance(TimeSpan.FromHours(2));

        var result = await CreateService().DeliverDueLettersAsync(BaseUrl, CancellationToken.None);

        Assert.Equal(1, result.Checked);
        Assert.Equal(1, result.Sent);
        Assert.Equal(0, result.Failed);
        var message = Assert.Single(emails.Sent);
        Assert.Equal("a@example.com", message.To);
        Assert.Contains("Açılmış", message.Subject);
        Assert.Contains($"{BaseUrl}/m/", message.Body);
    }

    [Fact]
    public async Task DeliverDueLettersAsync_DoesNotSendSameLetterTwice()
    {
        Seed("Açılmış", "a@example.com", TimeSpan.FromHours(1));
        time.Advance(TimeSpan.FromHours(2));

        await CreateService().DeliverDueLettersAsync(BaseUrl, CancellationToken.None);
        var second = await CreateService().DeliverDueLettersAsync(BaseUrl, CancellationToken.None);

        Assert.Equal(0, second.Checked);
        Assert.Single(emails.Sent);
        using var context = database.CreateContext();
        Assert.NotNull(Assert.Single(context.Letters).NotifiedAtUtc);
    }

    [Fact]
    public async Task DeliverDueLettersAsync_WhenSenderFails_CountsFailureAndRetriesLater()
    {
        Seed("Açılmış", "a@example.com", TimeSpan.FromHours(1));
        time.Advance(TimeSpan.FromHours(2));
        emails.ShouldFail = true;

        var failed = await CreateService().DeliverDueLettersAsync(BaseUrl, CancellationToken.None);

        Assert.Equal(1, failed.Failed);
        Assert.Equal(0, failed.Sent);
        using (var context = database.CreateContext())
        {
            Assert.Null(Assert.Single(context.Letters).NotifiedAtUtc);
        }

        emails.ShouldFail = false;
        var retried = await CreateService().DeliverDueLettersAsync(BaseUrl, CancellationToken.None);

        Assert.Equal(1, retried.Sent);
    }

    public void Dispose() => database.Dispose();
}
