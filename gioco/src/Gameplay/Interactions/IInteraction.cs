using Sanzen.Core.Levels;

namespace Sanzen.Gameplay.Interactions;

/// <summary>
/// Un tipo di interazione dei luoghi (ARCHITETTURA §11.3): uno per tipo di marcatore del <c>.livello</c> (mercante; poi letto,
/// baule, portale…), registrato in <c>Boot/GameComposition</c>. Fa nascere, per ogni suo marcatore, il posto che invita
/// (<see cref="InteractionSpot"/>). L'invito è di ogni PC, per il suo personaggio; ciò che usarla cambia nella partita è una
/// richiesta, e la decide l'ospite (da soli, questo PC), con la regola di Sanzen.Core. Se il luogo la offre lo dice
/// <see cref="PlaceUse"/>, prima: questo tipo non lo guarda.
/// </summary>
public interface IInteraction
{
    /// <summary>Il marcatore di cui è l'interazione.</summary>
    LevelMarkerKind Marker { get; }

    /// <summary>Il posto del marcatore <paramref name="marker"/>, già messo dove sta nel luogo, che non è ancora nell'albero.</summary>
    InteractionSpot Create(LevelMarker marker);
}
