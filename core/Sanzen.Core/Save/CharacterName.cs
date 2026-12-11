using Sanzen.Core.Common;

namespace Sanzen.Core.Save;

/// <summary>
/// Il nome del personaggio (T-013, RF-10): da 1 a <see cref="MaxLength"/> caratteri, senza gli spazi in
/// testa e in coda. I caratteri si contano come il campo di testo di Godot, uno per carattere Unicode
/// (non per unità UTF-16): il limite del campo e questa regola dicono la stessa cosa.
/// </summary>
public static class CharacterName
{
    /// <summary>La lunghezza massima del nome, dal criterio di T-013: un limite del formato, non un numero di bilanciamento.</summary>
    public const int MaxLength = 16;

    public static Result<string> Validate(string? name)
    {
        var trimmed = (name ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return Result<string>.Failure([new Error(SaveErrorCodes.CharacterNameEmpty, "il nome del personaggio è vuoto")]);
        }

        var length = trimmed.EnumerateRunes().Count();
        return length > MaxLength
            ? Result<string>.Failure([new Error(SaveErrorCodes.CharacterNameTooLong, $"il nome del personaggio ha {length} caratteri, al più {MaxLength}")])
            : Result<string>.Success(trimmed);
    }

    public static bool IsValid(string? name) => Validate(name).IsSuccess;
}
