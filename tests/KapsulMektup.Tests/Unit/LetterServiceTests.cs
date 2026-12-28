using KapsulMektup.Services;
using KapsulMektup.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace KapsulMektup.Tests.Unit;

public sealed class LetterServiceTests : IDisposable
{
    private readonly TestDatabase database = new();
    private readonly FakeTimeProvider time = TestClock.Create();

    private LetterService CreateService() =>
        new(database.CreateContext(), time, NullLogger<LetterService>.Instance);

    private static NewLetter ValidLetter(DateTime unlockAtUtc) =>
        new("Fatma", "alici@example.com", "Bir yıl sonraki bana", "Merhaba gelecek!", unlockAtUtc);

    [Fact]
    public async Task CreateAsync_WithValidInput_SavesLetter()
    {
        var service = CreateService();
        var unlockAt = TestClock.Start.UtcDateTime.AddDays(30);

        var result = await service.CreateAsync(ValidLetter(unlockAt), CancellationToken.None);

        Assert.True(result.Succeeded);
        using var context = database.CreateContext();
        var saved = Assert.Single(context.Letters);
        Assert.Equal("Bir yıl sonraki bana", saved.Title);
        Assert.Equal(unlockAt, saved.UnlockAtUtc);
        Assert.Equal(TestClock.Start.UtcDateTime, saved.CreatedAtUtc);
        Assert.Null(saved.NotifiedAtUtc);
    }

    [Fact]
    public async Task CreateAsync_WithUnlockInPast_ReturnsUnlockAtError()
    {
        var service = CreateService();

        var result = await service.CreateAsync(ValidLetter(TestClock.Start.UtcDateTime.AddHours(-1)), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains("UnlockAt", result.Errors.Keys);
        using var context = database.CreateContext();
        Assert.Empty(context.Letters);
    }

    [Fact]
    public async Task CreateAsync_WithUnlockLessThanOneMinuteAway_ReturnsUnlockAtError()
    {
        var service = CreateService();

        var result = await service.CreateAsync(ValidLetter(TestClock.Start.UtcDateTime.AddSeconds(30)), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains("UnlockAt", result.Errors.Keys);
    }

    [Fact]
    public async Task CreateAsync_WithUnlockExactlyOneMinuteAway_Succeeds()
    {
        var service = CreateService();

        var result = await service.CreateAsync(ValidLetter(TestClock.Start.UtcDateTime.AddMinutes(1)), CancellationToken.None);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task CreateAsync_WithUnlockMoreThanTenYearsAway_ReturnsUnlockAtError()
    {
        var service = CreateService();

        var result = await service.CreateAsync(ValidLetter(TestClock.Start.UtcDateTime.AddDays(3651)), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains("UnlockAt", result.Errors.Keys);
    }

    [Fact]
    public async Task CreateAsync_WithBlankFields_ReturnsErrorForEachField()
    {
        var service = CreateService();
        var input = new NewLetter(" ", null, "", "   ", TestClock.Start.UtcDateTime.AddDays(1));

        var result = await service.CreateAsync(input, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains("SenderName", result.Errors.Keys);
        Assert.Contains("Title", result.Errors.Keys);
        Assert.Contains("Body", result.Errors.Keys);
    }

    [Fact]
    public async Task CreateAsync_TrimsTextAndStoresBlankEmailAsNull()
    {
        var service = CreateService();
        var input = new NewLetter("  Emir  ", "   ", "  Başlık  ", "  Gövde  ", TestClock.Start.UtcDateTime.AddDays(1));

        var result = await service.CreateAsync(input, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal("Emir", result.Letter!.SenderName);
        Assert.Equal("Başlık", result.Letter.Title);
        Assert.Equal("Gövde", result.Letter.Body);
        Assert.Null(result.Letter.RecipientEmail);
    }

    [Fact]
    public async Task FindAsync_BeforeUnlock_ReturnsLockedWithRemainingTime()
    {
        var service = CreateService();
        var created = await service.CreateAsync(ValidLetter(TestClock.Start.UtcDateTime.AddHours(2)), CancellationToken.None);
        time.Advance(TimeSpan.FromMinutes(30));

        var lookup = await CreateService().FindAsync(created.Letter!.Id, CancellationToken.None);

        Assert.Equal(LetterState.Locked, lookup.State);
        Assert.Equal(TimeSpan.FromMinutes(90), lookup.Remaining);
    }

    [Fact]
    public async Task FindAsync_AtExactUnlockTime_ReturnsOpen()
    {
        var service = CreateService();
        var created = await service.CreateAsync(ValidLetter(TestClock.Start.UtcDateTime.AddHours(2)), CancellationToken.None);
        time.Advance(TimeSpan.FromHours(2));

        var lookup = await CreateService().FindAsync(created.Letter!.Id, CancellationToken.None);

        Assert.Equal(LetterState.Open, lookup.State);
        Assert.Equal("Merhaba gelecek!", lookup.Letter!.Body);
    }

    [Fact]
    public async Task FindAsync_WithUnknownId_ReturnsNotFound()
    {
        var lookup = await CreateService().FindAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(LetterState.NotFound, lookup.State);
        Assert.Null(lookup.Letter);
    }

    public void Dispose() => database.Dispose();
}
