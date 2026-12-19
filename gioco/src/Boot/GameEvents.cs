using System;
using System.Collections.Generic;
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

    /// <summary>Il colpo si vede arrivare su chi l'ha subito: i segni su di lui. Con una spada è quando la lama arriva, un attimo dopo <see cref="CombatantDamaged"/>; se no, subito.</summary>
    public event Action<CombatantDamaged>? BlowLanded;

    /// <summary>Chi sa quando un colpo si vede arrivare (<see cref="World.BlowShow"/>): vero se ci pensa lui, e poi chiama <see cref="Land"/>.</summary>
    public Func<CombatantDamaged, bool>? HoldBlow { get; set; }

    /// <summary>Se un colpo già deciso su quel combattente si deve ancora vedere arrivare.</summary>
    public Func<Guid, bool>? IsBlowComing { get; set; }

    /// <summary>Qualcuno ha schivato un colpo (SNZ-113): il segno discreto su di lui.</summary>
    public event Action<CombatantDodged>? CombatantDodged;

    /// <summary>Un nemico è stato ucciso (T-018): la scena salva la partita con l'esperienza appena data.</summary>
    public event Action<EnemyKilled>? EnemyKilled;

    internal void Raise(EnemyKilled kill) => EnemyKilled?.Invoke(kill);

    /// <summary>Un personaggio di un giocatore è morto (SNZ-42): lo vede solo chi decide, che lascia il corpo.</summary>
    public event Action<PlayerKilled>? PlayerKilled;

    internal void Raise(PlayerKilled kill) => PlayerKilled?.Invoke(kill);

    /// <summary>È passato il tempo della morte (SNZ-42): chi decide fa rinascere il personaggio al letto del campo base.</summary>
    public event Action<RespawnDue>? RespawnDue;

    internal void Raise(RespawnDue due) => RespawnDue?.Invoke(due);

    /// <summary>Un personaggio è andato KO (SNZ-203): lo vede solo chi decide.</summary>
    public event Action<PlayerDowned>? PlayerDowned;

    internal void Raise(PlayerDowned down) => PlayerDowned?.Invoke(down);

    /// <summary>Un compagno ha rialzato un personaggio KO (SNZ-203): lo vede solo chi decide.</summary>
    public event Action<PlayerRescued>? PlayerRescued;

    internal void Raise(PlayerRescued rescued) => PlayerRescued?.Invoke(rescued);

    /// <summary>La run di un personaggio nel dungeon è finita, coi punti della sua classe (SNZ-347): lo vede solo chi decide.</summary>
    public event Action<ClassRunEnded>? ClassRunEnded;

    internal void Raise(ClassRunEnded ended) => ClassRunEnded?.Invoke(ended);

    /// <summary>È cominciato un giorno nuovo (SNZ-42: i corpi vecchi spariscono).</summary>
    public event Action<DayStarted>? DayStarted;

    internal void Raise(DayStarted started) => DayStarted?.Invoke(started);

    /// <summary>
    /// Il conto delle quest può essere salito per chi era nel piano (SNZ-367): un'uccisione, un piano raggiunto o il boss vinto, dopo che le regole
    /// l'hanno contato (BACHECA_QUEST §1, D3). Lo vede solo chi decide, che manda il diario nuovo a chi è suo.
    /// </summary>
    public event Action<IReadOnlyList<Guid>>? QuestsCounted;

    internal void Raise(EnemyKilledOnFloor kill) => QuestsCounted?.Invoke(kill.Present);

    internal void Raise(FloorReached reached) => QuestsCounted?.Invoke(reached.Present);

    internal void Raise(BossDefeated defeated) => QuestsCounted?.Invoke(defeated.Present);

    internal void Raise(CharacterLeveledUp leveledUp) => CharacterLeveledUp?.Invoke(leveledUp);

    /// <summary>Il colpo è arrivato, a schermo.</summary>
    public void Land(CombatantDamaged damaged) => BlowLanded?.Invoke(damaged);

    internal void Raise(CombatantDamaged damaged)
    {
        CombatantDamaged?.Invoke(damaged);
        if (HoldBlow?.Invoke(damaged) != true)
        {
            Land(damaged);
        }
    }

    internal void Raise(CombatantDodged dodged) => CombatantDodged?.Invoke(dodged);

    /// <summary>Un colpo ha spinto via qualcuno (SNZ-299, il turbine): sul PC che decide, chi muove il suo corpo lo sposta.</summary>
    public event Action<CombatantKnockedBack>? CombatantKnockedBack;

    internal void Raise(CombatantKnockedBack knocked) => CombatantKnockedBack?.Invoke(knocked);

    /// <summary>Qualcuno ha ripreso vita da una cura (SNZ-225): il numero sopra di lui. Chi decide lo sa dalle regole, il client dalla vita detta dall'ospite.</summary>
    public event Action<CombatantHealed>? CombatantHealed;

    internal void Raise(CombatantHealed healed) => CombatantHealed?.Invoke(healed);
}
