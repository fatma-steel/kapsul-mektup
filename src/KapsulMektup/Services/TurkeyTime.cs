using System.Globalization;

namespace KapsulMektup.Services;

public static class TurkeyTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(3);

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static DateTime ToUtc(DateTime turkeyLocal) =>
        DateTime.SpecifyKind(DateTime.SpecifyKind(turkeyLocal, DateTimeKind.Unspecified) - Offset, DateTimeKind.Utc);

    public static DateTime ToTurkey(DateTime utc) =>
        DateTime.SpecifyKind(DateTime.SpecifyKind(utc, DateTimeKind.Utc) + Offset, DateTimeKind.Unspecified);

    public static string Format(DateTime utc) =>
        ToTurkey(utc).ToString("d MMMM yyyy, HH:mm", Turkish);

    public static string ToInputValue(DateTime utc) =>
        ToTurkey(utc).ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);

    public static DateTimeOffset ToOffset(DateTime utc) =>
        new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToOffset(Offset);
}
