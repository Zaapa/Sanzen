using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Ai;

/// <summary>Che cosa mostra un boss quando comincia un gesto (SNZ-40): una mossa, l'inciampo, o la riaccensione prima di una mossa.</summary>
public enum BossShowKind
{
    /// <summary>Niente: il primo valore, prima di ogni gesto.</summary>
    None,

    /// <summary>Comincia la mossa <see cref="BossShow.Move"/>.</summary>
    Move,

    /// <summary>La Giravolta andata a vuoto diventa l'inciampo.</summary>
    Stumble,

    /// <summary>Dopo il buio si riaccende, col colore della mossa <see cref="BossShow.Move"/>, che parte appena finita.</summary>
    Relight,
}

/// <summary>
/// Il gesto di un boss in un byte (SNZ-40): così lo porta la rete, nel numero dei gesti del nemico (<c>IShownGestures</c>), senza messaggi nuovi. Nei 5 bit
/// bassi quanti gesti ha cominciato (da 1 a 31, poi di nuovo 1: quando cambia ne è cominciato un altro; lo 0 è <see cref="Calm"/>, nessuno scontro,
/// SNZ-399), nei 3 alti quale: le mosse col loro numero, poi
/// l'inciampo, poi le riaccensioni nell'ordine delle mosse che ne hanno una. Con le 4 mosse e le 3 riaccensioni di <see cref="BossDef"/> sono 8.
/// Ogni PC lo legge con gli stessi dati, quindi vede le stesse mosse, gli stessi colori e lo stesso buio.
/// </summary>
/// <param name="Kind">Che cosa.</param>
/// <param name="Move">Il numero della mossa in <see cref="BossDef.Moves"/>, per una mossa o una riaccensione; −1 per l'inciampo.</param>
public readonly record struct BossShow(BossShowKind Kind, int Move)
{
    private const int CounterBits = 5;
    private const int CounterMask = (1 << CounterBits) - 1;

    /// <summary>
    /// Il byte del gesto numero <paramref name="counter"/>, da 1 in su. Nel byte il numero gira da 1 a 31 e salta lo 0, che è <see cref="Calm"/>
    /// (SNZ-399): due gesti di fila hanno comunque numeri diversi.
    /// </summary>
    public byte Pack(BossDef boss, int counter)
    {
        ArgumentNullException.ThrowIfNull(boss);
        ArgumentOutOfRangeException.ThrowIfLessThan(counter, 1);
        var code = Kind switch
        {
            BossShowKind.Move => Move,
            BossShowKind.Stumble => boss.Moves.Count,
            BossShowKind.Relight => boss.Moves.Count + 1 + RelightIndex(boss, Move),
            _ => throw new InvalidOperationException("Niente da mostrare."),
        };
        return (byte)((((counter - 1) % CounterMask) + 1) | (code << CounterBits));
    }

    /// <summary>Il gesto di un byte di <see cref="Pack"/>; <see cref="BossShowKind.None"/> se il byte non ne dice uno di questo boss.</summary>
    public static BossShow Unpack(BossDef boss, byte packed)
    {
        ArgumentNullException.ThrowIfNull(boss);
        var code = packed >> CounterBits;
        if (code < boss.Moves.Count)
        {
            return new BossShow(BossShowKind.Move, code);
        }

        if (code == boss.Moves.Count)
        {
            return new BossShow(BossShowKind.Stumble, -1);
        }

        var relight = code - boss.Moves.Count - 1;
        for (var index = 0; index < boss.Moves.Count; index++)
        {
            if (boss.Moves[index].Relight is not null && relight-- == 0)
            {
                return new BossShow(BossShowKind.Relight, index);
            }
        }

        return default;
    }

    /// <summary>
    /// Il byte di nessuno scontro (SNZ-399): prima della prima mossa, e dopo che lo scontro è perso (nessuno in piedi, <c>Knockouts.AnyoneStanding</c>). Chi decide lo rimette
    /// nel numero dei gesti, e ogni PC, anche chi entra dopo, sa che la grata della sala è aperta.
    /// </summary>
    public const byte Calm = 0;

    /// <summary>Se il byte dice uno scontro in corso: un gesto ha un numero da 1 a 31 (<see cref="Pack"/>), il byte <see cref="Calm"/> lo 0.</summary>
    public static bool IsEngaged(byte packed) => Counter(packed) != 0;

    /// <summary>Il numero di gesti di un byte: i 5 bit bassi.</summary>
    public static int Counter(byte packed) => packed & CounterMask;

    private static int RelightIndex(BossDef boss, int move)
    {
        if (move < 0 || move >= boss.Moves.Count || boss.Moves[move].Relight is null)
        {
            throw new ArgumentOutOfRangeException(nameof(move), move, "La mossa non segue il buio.");
        }

        return boss.Moves.Take(move).Count(one => one.Relight is not null);
    }
}
