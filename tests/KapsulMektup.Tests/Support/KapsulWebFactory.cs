using KapsulMektup.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace KapsulMektup.Tests.Support;

public class KapsulWebFactory : WebApplicationFactory<Program>
{
    public const string CronSecret = "test-cron-secret";

    private readonly string databasePath = Path.Combine(Path.GetTempPath(), $"kapsul-test-{Guid.NewGuid():N}.db");

    public FakeTimeProvider Time { get; } = TestClock.Create();

    public FakeEmailSender Emails { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("DATABASE_URL", string.Empty);
        builder.UseSetting("SQLITE_PATH", databasePath);
        builder.UseSetting("CRON_SECRET", CronSecret);
        builder.UseSetting("SMTP_HOST", string.Empty);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Time);
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        try
        {
            File.Delete(databasePath);
        }
        catch (IOException)
        {
        }
    }
}
