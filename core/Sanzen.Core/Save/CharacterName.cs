using Sanzen.Core.Common;

namespace Sanzen.Core.Save;

/// <summary>
/// Il nome del personaggio (T-013, RF-10): da 1 a <see cref="MaxLength"/> caratteri, contati sul nome
/// ripulito da <see cref="NameText.Clean"/> (senza caratteri di controllo e di formato né spazi ai bordi). I caratteri si contano come il campo di testo di Godot, uno per carattere Unicode
/// (non per unità UTF-16): il limite del campo e questa regola dicono la stessa cosa.
/// </summary>
public static class CharacterName
{
    /// <summary>La lunghezza massima del nome, dal criterio di T-013: un limite del formato, non un numero di bilanciamento.</summary>
    public const int MaxLength = 16;

    public static Result<string> Validate(string? name)
    {
        var trimmed = NameText.Clean(name);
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

    /// <summary>
    /// Il testo del campo mentre si scrive: senza caratteri di controllo e di formato, senza spazi in testa
    /// e con al più <see cref="MaxLength"/> caratteri, così il limite vale sul nome che si salverà. Gli
    /// spazi in coda restano, perché dopo uno spazio si scrive la parola seguente.
    /// </summary>
    public static string FitField(string? text)
    {
        var visible = NameText.RemoveInvisible(text).TrimStart();
        return string.Concat(visible.EnumerateRunes().Take(MaxLength).Select(rune => rune.ToString()));
    }
}
