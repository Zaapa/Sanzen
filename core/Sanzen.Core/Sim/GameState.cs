using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Death;
using Sanzen.Core.Rules.Guild;
using Sanzen.Core.Rules.Time;

namespace Sanzen.Core.Sim;

/// <summary>
/// Lo stato della partita in una simulazione (ARCHITETTURA §11.4), uno stato per area: le card ne
/// aggiungono il loro. Nasce vuoto con <see cref="SimulationBuilder"/>; il gioco lo riempie dal
/// salvataggio quando si entra in partita.
/// </summary>
public sealed class GameState
{
    /// <summary>Le stanze di riposo dei piani aperti (SNZ-171): le apre il gioco, non si salvano.</summary>
    public Shelters Shelters { get; } = new();

    /// <summary>Il giorno e l'ora della partita (SNZ-23).</summary>
    public GameCalendar Calendar { get; } = new();

    /// <summary>Livello, esperienza e posto dei personaggi presenti (T-014).</summary>
    public CharacterProgression Progression { get; } = new();

    /// <summary>Chi combatte in partita, personaggi e nemici (T-018).</summary>
    public CombatState Combat { get; } = new();

    /// <summary>Chi è morto e aspetta di rinascere (SNZ-42).</summary>
    public Deaths Deaths { get; } = new();

    /// <summary>Chi è KO e chi lo sta rianimando (SNZ-203).</summary>
    public Knockouts Knockouts { get; } = new();

    /// <summary>I diari delle quest della bacheca della gilda, uno per giocatore (SNZ-366).</summary>
    public QuestJournals Quests { get; } = new();

    /// <summary>Le run aperte nel dungeon, una per personaggio, coi piani, i nemici e il boss che contano per i punti di classe (SNZ-347).</summary>
    public ClassRuns Runs { get; } = new();
}
