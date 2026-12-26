namespace KapsulMektup.Models;

public record LetterCreatedViewModel(Guid Id, string Title, string Link, DateTime UnlockAtUtc, bool HasEmail);

public record LockedLetterViewModel(string Title, string SenderName, DateTime CreatedAtUtc, DateTime UnlockAtUtc, long RemainingSeconds);

public record OpenLetterViewModel(string Title, string SenderName, string Body, DateTime CreatedAtUtc, DateTime UnlockAtUtc);

public record ErrorViewModel(int StatusCode, string Message);
