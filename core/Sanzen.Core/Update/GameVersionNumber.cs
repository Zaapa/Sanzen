using System.Globalization;

namespace Sanzen.Core.Update;

/// <summary>
/// Una versione del gioco nella sola forma ammessa (ARCHITETTURA §12.2, M-2, G-7): tre parti separate da
/// «.», ognuna un intero da 0 a <see cref="MaxPart"/> senza zeri in testa, al più <see cref="MaxLength"/>
/// caratteri, niente altro. Si confronta parte per parte, come numeri (<c>0.10.0</c> viene dopo
/// <c>0.9.0</c>). Si ottiene solo da <see cref="TryParse"/>: una versione che arriva da fuori (il manifesto,
/// <c>serverGameVersion</c>) passa di qui prima di essere confrontata o messa nel nome di un tag.
/// </summary>
public readonly record struct GameVersionNumber : IComparable<GameVersionNumber>
{
    /// <summary>Il valore più alto di una parte.</summary>
    public const int MaxPart = 9999;

    /// <summary>La lunghezza più alta del testo: tre parti da quattro cifre e due punti.</summary>
    public const int MaxLength = 14;

    private const int Parts = 3;

    private GameVersionNumber(int major, int minor, int patch) => (Major, Minor, Patch) = (major, minor, patch);

    public int Major { get; }

    public int Minor { get; }

    public int Patch { get; }

    /// <summary>Il nome del tag della release: <c>v</c> più la versione (proposta §5).</summary>
    public string ReleaseTag => "v" + ToString();

    /// <summary>Legge <paramref name="text"/> se è esattamente nella forma; altrimenti <c>false</c>.</summary>
    public static bool TryParse(string? text, out GameVersionNumber version)
    {
        version = default;
        if (text is null || text.Length == 0 || text.Length > MaxLength)
        {
            return false;
        }

        var parts = new int[Parts];
        var index = 0;
        foreach (var part in text.Split('.'))
        {
            if (index == Parts || !TryParsePart(part, out parts[index]))
            {
                return false;
            }

            index++;
        }

        if (index != Parts)
        {
            return false;
        }

        version = new GameVersionNumber(parts[0], parts[1], parts[2]);
        return true;
    }

    public int CompareTo(GameVersionNumber other)
    {
        var major = Major.CompareTo(other.Major);
        if (major != 0)
        {
            return major;
        }

        var minor = Minor.CompareTo(other.Minor);
        return minor != 0 ? minor : Patch.CompareTo(other.Patch);
    }

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Major}.{Minor}.{Patch}");

    public static bool operator <(GameVersionNumber left, GameVersionNumber right) => left.CompareTo(right) < 0;

    public static bool operator >(GameVersionNumber left, GameVersionNumber right) => left.CompareTo(right) > 0;

    public static bool operator <=(GameVersionNumber left, GameVersionNumber right) => left.CompareTo(right) <= 0;

    public static bool operator >=(GameVersionNumber left, GameVersionNumber right) => left.CompareTo(right) >= 0;

    // Solo le cifre ASCII: char.IsDigit ammetterebbe anche le cifre di altri alfabeti.
    private static bool TryParsePart(string part, out int value)
    {
        value = 0;
        if (part.Length == 0 || part.Length > 4 || (part.Length > 1 && part[0] == '0'))
        {
            return false;
        }

        foreach (var c in part)
        {
            if (c is < '0' or > '9')
            {
                return false;
            }

            value = (value * 10) + (c - '0');
        }

        return value <= MaxPart;
    }
}
