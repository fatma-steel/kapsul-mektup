namespace KapsulMektup.Services;

public record NewLetter(string SenderName, string Title, string Body, DateTime UnlockAtUtc);
