using System.Collections.Concurrent;
using KapsulMektup.Services;

namespace KapsulMektup.Tests.Support;

public class FakeEmailSender : IEmailSender
{
    public ConcurrentQueue<EmailMessage> Sent { get; } = new();

    public bool ShouldFail { get; set; }

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        if (ShouldFail)
        {
            throw new InvalidOperationException("SMTP sunucusuna ulaşılamadı.");
        }

        Sent.Enqueue(message);
        return Task.CompletedTask;
    }
}
