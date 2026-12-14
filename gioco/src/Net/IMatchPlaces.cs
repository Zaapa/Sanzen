using Godot;
using Sanzen.Core.Save;

namespace Sanzen.Net;

/// <summary>
/// Ciò che la partita chiede ai luoghi del gioco (SNZ-24, ARCHITETTURA §6.4): ognuno viaggia per conto suo, quindi l'ospite tiene
/// costruiti anche i luoghi in cui c'è solo un altro. Li tiene <c>GamePlaces</c>.
/// </summary>
public interface IMatchPlaces
{
    /// <summary>Il punto del mondo di un posto salvato.</summary>
    Vector3 PointOf(CharacterLocation location);

    /// <summary>Il nome del luogo in cui sta un punto del mondo.</summary>
    string NameAt(Vector3 point);

    /// <summary>Costruisce, se non c'è già, il luogo in cui sta <paramref name="point"/>: lì sta arrivando qualcuno.</summary>
    void Prepare(Vector3 point);

    /// <summary>Se chi era in <paramref name="from"/> e dice di essere in <paramref name="to"/> ha usato un'uscita.</summary>
    bool IsTravel(Vector3 from, Vector3 to);
}
