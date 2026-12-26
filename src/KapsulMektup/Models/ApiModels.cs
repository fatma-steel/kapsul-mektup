namespace KapsulMektup.Models;

public record LetterCreatedResponse(Guid Id, DateTimeOffset UnlockAt, string Url);

public record LockedLetterResponse(Guid Id, string Status, string Title, DateTimeOffset UnlockAt, long RemainingSeconds);

public record OpenLetterResponse(Guid Id, string Status, string Title, string SenderName, string Body, DateTimeOffset CreatedAt, DateTimeOffset UnlockAt);

public record DeliveryRunResponse(int Checked, int Sent, int Failed);
