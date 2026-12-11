using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;

namespace Sanzen.Core.Sim;

/// <summary>
/// Lo stato della partita in una simulazione (ARCHITETTURA §11.4), uno stato per area: le card ne
/// aggiungono il loro. Nasce vuoto con <see cref="SimulationBuilder"/>; il gioco lo riempie dal
/// salvataggio quando si entra in partita.
/// </summary>
public sealed class GameState
{
    /// <summary>Livello, esperienza e posto dei personaggi presenti (T-014).</summary>
    public CharacterProgression Progression { get; } = new();

    /// <summary>Chi combatte in partita, personaggi e nemici (T-018).</summary>
    public CombatState Combat { get; } = new();
}
