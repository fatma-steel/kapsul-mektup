using System.Net;
using System.Net.Mail;

namespace KapsulMektup.Services;

public record EmailMessage(string To, string Subject, string Body);

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

public class SmtpOptions
{
    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 587;

    public string User { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string From { get; set; } = string.Empty;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(From);

    public static SmtpOptions FromConfiguration(IConfiguration configuration)
    {
        var options = new SmtpOptions
        {
            Host = configuration["SMTP_HOST"] ?? string.Empty,
            User = configuration["SMTP_USER"] ?? string.Empty,
            Password = configuration["SMTP_PASSWORD"] ?? string.Empty,
            From = configuration["SMTP_FROM"] ?? string.Empty,
        };

        if (int.TryParse(configuration["SMTP_PORT"], out var port) && port > 0)
        {
            options.Port = port;
        }

        return options;
    }
}

public class SmtpEmailSender(SmtpOptions options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        using var client = new SmtpClient(options.Host, options.Port)
        {
            EnableSsl = true,
            DeliveryMethod = SmtpDeliveryMethod.Network,
        };

        if (!string.IsNullOrWhiteSpace(options.User))
        {
            client.Credentials = new NetworkCredential(options.User, options.Password);
        }

        using var mail = new MailMessage(options.From, message.To, message.Subject, message.Body)
        {
            IsBodyHtml = false,
        };

        await client.SendMailAsync(mail, cancellationToken);
        logger.LogInformation("Bildirim e-postası gönderildi: {Recipient}", MaskEmail(message.To));
    }

    internal static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        return at <= 1 ? "***" + email[Math.Max(at, 0)..] : email[0] + "***" + email[at..];
    }
}

public class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        logger.LogWarning(
            "SMTP ayarlanmadığı için e-posta gönderilmedi. Alıcı: {Recipient}, Konu: {Subject}",
            SmtpEmailSender.MaskEmail(message.To),
            message.Subject);
        return Task.CompletedTask;
    }
}
