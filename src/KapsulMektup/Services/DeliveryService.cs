using KapsulMektup.Data;
using KapsulMektup.Models;
using Microsoft.EntityFrameworkCore;

namespace KapsulMektup.Services;

public class DeliveryService(
    AppDbContext db,
    IEmailSender emailSender,
    TimeProvider timeProvider,
    ILogger<DeliveryService> logger)
{
    public async Task<DeliveryRunResponse> DeliverDueLettersAsync(string baseUrl, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var dueLetters = await db.Letters
            .Where(letter => letter.NotifiedAtUtc == null
                && letter.RecipientEmail != null
                && letter.UnlockAtUtc <= now)
            .OrderBy(letter => letter.UnlockAtUtc)
            .Take(LetterRules.DeliveryBatchSize)
            .ToListAsync(cancellationToken);

        var sent = 0;
        var failed = 0;

        foreach (var letter in dueLetters)
        {
            try
            {
                await emailSender.SendAsync(BuildMessage(letter, baseUrl), cancellationToken);
                letter.NotifiedAtUtc = now;
                sent++;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failed++;
                logger.LogError(exception, "Mektup bildirimi gönderilemedi: {LetterId}", letter.Id);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Teslim turu tamamlandı. Kontrol: {Checked}, gönderilen: {Sent}, hatalı: {Failed}",
            dueLetters.Count,
            sent,
            failed);

        return new DeliveryRunResponse(dueLetters.Count, sent, failed);
    }

    public static EmailMessage BuildMessage(Letter letter, string baseUrl)
    {
        var link = $"{baseUrl.TrimEnd('/')}/m/{letter.Id}";
        var subject = $"Kapsül Mektup açıldı: {letter.Title}";
        var body =
            $"Merhaba,\n\n" +
            $"{letter.SenderName} tarafından {TurkeyTime.Format(letter.CreatedAtUtc)} tarihinde yazılan " +
            $"\"{letter.Title}\" başlıklı mektubun kilidi açıldı.\n\n" +
            $"Okumak için: {link}\n\n" +
            "Kapsül Mektup";

        return new EmailMessage(letter.RecipientEmail!, subject, body);
    }
}
