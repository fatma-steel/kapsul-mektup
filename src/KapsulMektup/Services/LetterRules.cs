namespace KapsulMektup.Services;

public static class LetterRules
{
    public static readonly TimeSpan MinimumLockDuration = TimeSpan.FromMinutes(1);

    public static readonly TimeSpan MaximumLockDuration = TimeSpan.FromDays(3650);

    public const int DeliveryBatchSize = 50;
}
