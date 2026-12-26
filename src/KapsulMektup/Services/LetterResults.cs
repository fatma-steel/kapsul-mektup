using KapsulMektup.Models;

namespace KapsulMektup.Services;

public class CreateLetterResult
{
    private CreateLetterResult(Letter? letter, IReadOnlyDictionary<string, string[]> errors)
    {
        Letter = letter;
        Errors = errors;
    }

    public Letter? Letter { get; }

    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public bool Succeeded => Letter is not null;

    public static CreateLetterResult Success(Letter letter) =>
        new(letter, new Dictionary<string, string[]>());

    public static CreateLetterResult Failure(IReadOnlyDictionary<string, string[]> errors) =>
        new(null, errors);
}

public enum LetterState
{
    NotFound,
    Locked,
    Open,
}

public record LetterLookup(LetterState State, Letter? Letter, TimeSpan Remaining)
{
    public static LetterLookup NotFound() => new(LetterState.NotFound, null, TimeSpan.Zero);

    public static LetterLookup Locked(Letter letter, TimeSpan remaining) => new(LetterState.Locked, letter, remaining);

    public static LetterLookup Open(Letter letter) => new(LetterState.Open, letter, TimeSpan.Zero);
}
