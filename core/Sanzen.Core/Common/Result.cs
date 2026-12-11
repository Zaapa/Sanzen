namespace Sanzen.Core.Common;

/// <summary>
/// Il risultato di un'operazione che può non riuscire per un motivo atteso (ARCHITETTURA §9.2): o un
/// valore, o uno o più errori. Un'eccezione resta solo per i difetti.
/// </summary>
public sealed class Result<T>
{
    private readonly T? _value;

    private Result(T? value, IReadOnlyList<Error> errors)
    {
        _value = value;
        Errors = errors;
    }

    public bool IsSuccess => Errors.Count == 0;

    public IReadOnlyList<Error> Errors { get; }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Il risultato non è riuscito: {Errors.Count} errori ({Errors[0]}).");

    public static Result<T> Success(T value) => new(value, []);

    public static Result<T> Failure(IEnumerable<Error> errors)
    {
        var list = errors.ToList();
        if (list.Count == 0)
        {
            throw new ArgumentException("Un risultato non riuscito ha almeno un errore.", nameof(errors));
        }

        return new Result<T>(default, list);
    }
}
