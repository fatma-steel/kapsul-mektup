namespace KapsulMektup.Models;

public class Letter
{
    public const int SenderNameMaxLength = 60;
    public const int TitleMaxLength = 120;
    public const int BodyMaxLength = 5000;
    public const int EmailMaxLength = 254;

    public Guid Id { get; set; }

    public string SenderName { get; set; } = string.Empty;

    public string? RecipientEmail { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UnlockAtUtc { get; set; }

    public DateTime? NotifiedAtUtc { get; set; }

    public bool IsUnlocked(DateTime nowUtc) => nowUtc >= UnlockAtUtc;
}
