namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Il controllo dell'ospite sul movimento di un client (T-010, ARCHITETTURA §6.1, A-04). Il client muove
/// il proprio personaggio e manda posizione e direzione con l'istante del suo orologio; l'ospite tiene
/// l'ultima posizione buona e accetta uno stato nuovo se la distanza è plausibile per la velocità massima
/// (quella di <c>Movement.Velocity</c>, cioè il parametro <c>player.moveSpeed</c>) nel tempo passato, con
/// un margine per il ritmo d'invio. Uno stato non plausibile non passa: l'epoca si alza e il client torna
/// all'ultima posizione buona; gli stati dell'epoca vecchia, partiti prima che la correzione arrivasse,
/// si scartano in silenzio, come quelli vecchi o fuori ordine. Il primo stato di un'epoca si confronta
/// con l'ultima posizione buona senza tempo, col solo margine fisso.
/// </summary>
public sealed class MoveAuthority(BodyState start, float maxSpeed)
{
    /// <summary>Il margine sulla velocità: il ritmo d'invio e l'orologio del client non sono esatti.</summary>
    public const float SpeedTolerance = 0.25f;

    /// <summary>Il margine fisso sulla distanza, in metri (anche il primo passo di un'epoca).</summary>
    public const float DistanceSlack = 0.5f;

    private bool _hasClientStamp;

    /// <summary>L'ultima posizione buona: dove l'ospite e gli altri vedono il personaggio.</summary>
    public BodyState LastGood { get; private set; } = start;

    /// <summary>Il numero di correzioni mandate; il client lo rimanda con ogni stato.</summary>
    public int Epoch { get; private set; }

    public MoveVerdict Submit(int epoch, BodyState state)
    {
        if (epoch != Epoch || (_hasClientStamp && state.Stamp <= LastGood.Stamp))
        {
            return MoveVerdict.Stale;
        }

        var elapsedSec = _hasClientStamp ? (state.Stamp - LastGood.Stamp) / 1000f : 0f;
        var allowed = (maxSpeed * elapsedSec * (1f + SpeedTolerance)) + DistanceSlack;
        if (!state.IsFinite || LastGood.DistanceTo(state) > allowed)
        {
            Epoch++;
            _hasClientStamp = false;
            return MoveVerdict.Rejected;
        }

        LastGood = state;
        _hasClientStamp = true;
        return MoveVerdict.Accepted;
    }
}
