using KapsulMektup.Controllers.Api;
using KapsulMektup.Services;

namespace KapsulMektup.Tests.Unit;

public class HelperTests
{
    [Fact]
    public void TurkeyTime_ToUtc_SubtractsThreeHours()
    {
        var local = new DateTime(2026, 12, 31, 23, 30, 0, DateTimeKind.Unspecified);

        var utc = TurkeyTime.ToUtc(local);

        Assert.Equal(new DateTime(2026, 12, 31, 20, 30, 0, DateTimeKind.Utc), utc);
        Assert.Equal(DateTimeKind.Utc, utc.Kind);
    }

    [Fact]
    public void TurkeyTime_RoundTripsBetweenUtcAndLocal()
    {
        var utc = new DateTime(2027, 1, 1, 9, 15, 0, DateTimeKind.Utc);

        var local = TurkeyTime.ToTurkey(utc);

        Assert.Equal(new DateTime(2027, 1, 1, 12, 15, 0), local);
        Assert.Equal(utc, TurkeyTime.ToUtc(local));
        Assert.Equal("2027-01-01T12:15", TurkeyTime.ToInputValue(utc));
    }

    [Fact]
    public void DatabaseUrl_ConvertsPostgresUriToNpgsqlFormat()
    {
        var result = DatabaseUrl.ToNpgsqlConnectionString(
            "postgresql://kapsul_user:s%40fe@ep-cool-name.eu-central-1.aws.neon.tech/kapsuldb?sslmode=require&channel_binding=require");

        Assert.Contains("Host=ep-cool-name.eu-central-1.aws.neon.tech", result);
        Assert.Contains("Port=5432", result);
        Assert.Contains("Database=kapsuldb", result);
        Assert.Contains("Username=kapsul_user", result);
        Assert.Contains("Password=s@fe", result);
        Assert.Contains("SSL Mode=Require", result);
    }

    [Fact]
    public void DatabaseUrl_KeepsKeyValueConnectionStringAsIs()
    {
        const string connectionString = "Host=localhost;Database=kapsul;Username=postgres;Password=postgres";

        Assert.Equal(connectionString, DatabaseUrl.ToNpgsqlConnectionString(connectionString));
    }

    [Fact]
    public void DatabaseUrl_WithEmptyValue_Throws()
    {
        Assert.Throws<ArgumentException>(() => DatabaseUrl.ToNpgsqlConnectionString(" "));
    }

    [Theory]
    [InlineData("gizli-anahtar", "gizli-anahtar", true)]
    [InlineData("gizli-anahtar", "yanlis-anahtar", false)]
    [InlineData("gizli-anahtar", "", false)]
    public void DeliveriesApi_SecretsMatch_ComparesExactly(string expected, string provided, bool match)
    {
        Assert.Equal(match, DeliveriesApiController.SecretsMatch(expected, provided));
    }
}
