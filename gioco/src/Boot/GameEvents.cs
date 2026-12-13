using System;
using Sanzen.Core.Events;

namespace Sanzen.Boot;

/// <summary>
/// I fatti della simulazione che la UI mostra (ARCHITETTURA §9.2: eventi C# verso la UI). Lo riempie solo
/// la sottoscrizione fatta in <see cref="GameComposition"/> (E-5); i nodi si iscrivono ai suoi eventi e se
/// ne staccano quando escono dall'albero.
/// </summary>
public sealed class GameEvents
{
    /// <summary>Un personaggio è salito di livello (T-014).</summary>
    public event Action<CharacterLeveledUp>? CharacterLeveledUp;

    /// <summary>Qualcuno ha subito un colpo (T-018): il segnale sul colpito.</summary>
    public event Action<CombatantDamaged>? CombatantDamaged;

    /// <summary>Qualcuno ha schivato un colpo (SNZ-113): il segno discreto su di lui.</summary>
    public event Action<CombatantDodged>? CombatantDodged;

    /// <summary>Un nemico è stato ucciso (T-018): la scena salva la partita con l'esperienza appena data.</summary>
    public event Action<EnemyKilled>? EnemyKilled;

    internal void Raise(EnemyKilled kill) => EnemyKilled?.Invoke(kill);

    internal void Raise(CharacterLeveledUp leveledUp) => CharacterLeveledUp?.Invoke(leveledUp);

    internal void Raise(CombatantDamaged damaged) => CombatantDamaged?.Invoke(damaged);

    internal void Raise(CombatantDodged dodged) => CombatantDodged?.Invoke(dodged);
}
