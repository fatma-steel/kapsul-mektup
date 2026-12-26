namespace KapsulMektup.Services;

public record NewLetter(string SenderName, string? RecipientEmail, string Title, string Body, DateTime UnlockAtUtc);
