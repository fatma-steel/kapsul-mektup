using KapsulMektup.Data;
using KapsulMektup.Models;
using Microsoft.EntityFrameworkCore;

namespace KapsulMektup.Services;

public class LetterService(AppDbContext db, TimeProvider timeProvider, ILogger<LetterService> logger)
{
    public DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public IReadOnlyDictionary<string, string[]> Validate(NewLetter input)
    {
        var errors = new Dictionary<string, string[]>();
        var now = UtcNow;
        var unlockAt = DateTime.SpecifyKind(input.UnlockAtUtc, DateTimeKind.Utc);

        if (string.IsNullOrWhiteSpace(input.SenderName))
        {
            errors["SenderName"] = ["Adınızı yazın."];
        }

        if (string.IsNullOrWhiteSpace(input.Title))
        {
            errors["Title"] = ["Mektuba bir başlık verin."];
        }

        if (string.IsNullOrWhiteSpace(input.Body))
        {
            errors["Body"] = ["Mektup boş olamaz."];
        }

        if (unlockAt < now + LetterRules.MinimumLockDuration)
        {
            errors["UnlockAt"] = ["Açılış zamanı şu andan en az 1 dakika sonra olmalı."];
        }
        else if (unlockAt > now + LetterRules.MaximumLockDuration)
        {
            errors["UnlockAt"] = ["Açılış zamanı en fazla 10 yıl sonrası olabilir."];
        }

        return errors;
    }

    public async Task<CreateLetterResult> CreateAsync(NewLetter input, CancellationToken cancellationToken)
    {
        var errors = Validate(input);
        if (errors.Count > 0)
        {
            return CreateLetterResult.Failure(errors);
        }

        var letter = new Letter
        {
            Id = Guid.NewGuid(),
            SenderName = input.SenderName.Trim(),
            RecipientEmail = string.IsNullOrWhiteSpace(input.RecipientEmail) ? null : input.RecipientEmail.Trim(),
            Title = input.Title.Trim(),
            Body = input.Body.Trim(),
            CreatedAtUtc = UtcNow,
            UnlockAtUtc = DateTime.SpecifyKind(input.UnlockAtUtc, DateTimeKind.Utc),
        };

        db.Letters.Add(letter);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Yeni mektup kilitlendi: {LetterId}, açılış {UnlockAtUtc:o}", letter.Id, letter.UnlockAtUtc);

        return CreateLetterResult.Success(letter);
    }

    public async Task<LetterLookup> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var letter = await db.Letters.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (letter is null)
        {
            return LetterLookup.NotFound();
        }

        var now = UtcNow;
        return letter.IsUnlocked(now)
            ? LetterLookup.Open(letter)
            : LetterLookup.Locked(letter, letter.UnlockAtUtc - now);
    }
}
