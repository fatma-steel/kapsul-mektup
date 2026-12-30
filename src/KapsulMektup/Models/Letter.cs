namespace KapsulMektup.Models;

public class Letter
{
    public const int SenderNameMaxLength = 60;
    public const int TitleMaxLength = 120;
    public const int BodyMaxLength = 5000;

    public Guid Id { get; set; }

    public string SenderName { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UnlockAtUtc { get; set; }

    public bool IsUnlocked(DateTime nowUtc) => nowUtc >= UnlockAtUtc;
}
