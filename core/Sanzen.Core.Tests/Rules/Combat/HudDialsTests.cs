using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Sim;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

/// <summary>
/// SNZ-302: come l'HUD mostra le abilità e gli stati (docs/ABILITA_CLASSE.md §7). L'arco di uno stato e l'ombra di una ricarica si svuotano dal tempo
/// intero visto alla partenza; le icone degli stati vengono nell'ordine fisso, il temprato non si vede da congelato e lo scudo proprio non è «protetto»;
/// l'icona di un'abilità ha i secondi interi, è grigia quando non partirebbe ed è accesa se incoccata, col colore del suo effetto.
/// </summary>
public sealed class HudDialsTests
{
    private const double Step = 1.0 / 60;

    private static StatusParameters Status => Content.Parameters.Status;

    // ---------------------------------------------------------------- il tempo che scende

    [Fact]
    public void Drain_GoesFromFullToEmpty_AsTheTimeRunsOut()
    {
        var drain = new Drain();

        Assert.Equal(1, drain.Fill(8));
        Assert.Equal(0.5, drain.Fill(4), 6);
        Assert.Equal(0.125, drain.Fill(1), 6);
        Assert.Equal(0, drain.Fill(0));
        Assert.Equal(0, drain.Whole);
    }

    [Fact]
    public void Drain_StartsAgain_WhenTheTimeRisesAgain_ButNotForASmallCorrection()
    {
        var drain = new Drain();
        drain.Fill(5);
        drain.Fill(2);

        // L'ospite ritocca di poco quello che resta: non è uno stato nuovo.
        Assert.Equal(2.1 / 5, drain.Fill(2.1), 6);

        // Rinnovato: riparte pieno, col suo tempo.
        Assert.Equal(1, drain.Fill(5));
        Assert.Equal(5, drain.Whole);
        Assert.Equal(0.5, drain.Fill(2.5), 6);
    }

    // ---------------------------------------------------------------- gli stati

    [Fact]
    public void Statuses_ABurningEnemy_HasTheFlame_WhoseArcEmpties()
    {
        var (dial, goblin) = (new StatusDial(), Enemy(Id(2)));
        var badges = new StatusBadge[StatusDial.Most];
        goblin.Statuses.Burn(Player(Id(1)), 2, 5, 1, _ => { });

        Assert.Equal(1, dial.Read(goblin.Statuses, goblin.Id, badges));
        Assert.Equal(new StatusBadge(StatusBadgeKind.Burning, 1), badges[0]);

        goblin.Statuses.Tick(2.5);
        Assert.Equal(1, dial.Read(goblin.Statuses, goblin.Id, badges));
        Assert.Equal(StatusBadgeKind.Burning, badges[0].Kind);
        Assert.Equal(0.5, badges[0].Fill, 6);

        goblin.Statuses.Tick(3);
        Assert.Equal(0, dial.Read(goblin.Statuses, goblin.Id, badges));
    }

    [Fact]
    public void Statuses_AFrozenEnemy_HasTheFlake_ThenTheGreyFlakeWhenTempered()
    {
        var (dial, goblin) = (new StatusDial(), Enemy(Id(2)));
        var badges = new StatusBadge[StatusDial.Most];
        Assert.Equal(FreezeOutcome.Frozen, goblin.Statuses.Freeze(3, Status));

        Assert.Equal(1, dial.Read(goblin.Statuses, goblin.Id, badges));
        Assert.Equal(new StatusBadge(StatusBadgeKind.Frozen, 1), badges[0]);

        for (var left = 3.2; left > 0; left -= Step)
        {
            goblin.Statuses.Tick(Step);
        }

        Assert.False(goblin.Statuses.IsFrozen);
        Assert.Equal(1, dial.Read(goblin.Statuses, goblin.Id, badges));
        Assert.Equal(StatusBadgeKind.Tempered, badges[0].Kind);
        Assert.InRange(badges[0].Fill, 0.9, 1);
    }

    [Fact]
    public void Statuses_ComeInTheirOrder_AndTheBossChillCountsItsStacks()
    {
        var (dial, boss) = (new StatusDial(), new Combatant(Id(9), CombatTeam.Enemies, Enemy(Id(9), 500).Stats) { Rank = StageRank.Boss });
        var badges = new StatusBadge[StatusDial.Most];
        boss.Statuses.Freeze(3, Status);
        boss.Statuses.Freeze(3, Status);
        boss.Statuses.Taunt(Player(Id(1)), 5, Status);

        Assert.Equal(2, dial.Read(boss.Statuses, boss.Id, badges));
        Assert.Equal(new StatusBadge(StatusBadgeKind.Taunted, 1), badges[0]);
        Assert.Equal(new StatusBadge(StatusBadgeKind.Chilled, 1, 2), badges[1]);
    }

    [Fact]
    public void Statuses_TheAllyIsSheltered_ButTheGuardiansOwnShieldIsNot()
    {
        var (dial, warrior, ally) = (new StatusDial(), Player(Id(1)), Player(Id(3)));
        var badges = new StatusBadge[StatusDial.Most];
        ally.Statuses.Shelter(warrior, 4);
        warrior.Statuses.Shelter(warrior, 4);

        Assert.Equal(1, dial.Read(ally.Statuses, ally.Id, badges));
        Assert.Equal(new StatusBadge(StatusBadgeKind.Sheltered, 1), badges[0]);
        Assert.Equal(0, new StatusDial().Read(warrior.Statuses, warrior.Id, badges));

        // Sul PC del compagno gli stati arrivano dall'ospite, già scesi un poco: l'arco parte pieno lo stesso.
        var shown = Player(Id(3));
        shown.Statuses.Show(ally.Statuses.Snapshot() with { Sheltered = 3.9 });
        var seen = new StatusDial();
        Assert.Equal(1, seen.Read(shown.Statuses, shown.Id, badges));
        Assert.Equal(1, badges[0].Fill);
    }

    [Fact]
    public void Statuses_WantRoomForEveryBadge()
    {
        var goblin = Enemy(Id(2));

        Assert.Throws<ArgumentException>(() => new StatusDial().Read(goblin.Statuses, goblin.Id, new StatusBadge[StatusDial.Most - 1]));
    }

    // ---------------------------------------------------------------- le abilità

    [Fact]
    public void Ability_InRecharge_HasTheShadeAndTheWholeSecondsLeft()
    {
        var (dial, archer) = (new AbilityDial(), Archer());
        var fire = Content.Abilities.Get(Fire);

        Assert.Equal(new AbilityLook(0, 0, false, false), dial.Read(archer, 0, fire, null));

        archer.Abilities.StartCooldown(Fire, 8);
        Assert.Equal(new AbilityLook(1, 8, false, false), dial.Read(archer, 0, fire, null));

        archer.Abilities.Tick(3.5);
        var look = dial.Read(archer, 0, fire, null);
        Assert.Equal(4.5 / 8, look.Shade, 6);
        Assert.Equal(5, look.SecondsLeft);

        archer.Abilities.Tick(4.5);
        Assert.Equal(new AbilityLook(0, 0, false, false), dial.Read(archer, 0, fire, null));
    }

    [Fact]
    public void Ability_Nocked_IsLit_AndTheOtherIsNot()
    {
        var (dial, archer) = (new AbilityDial(), Archer());

        Assert.True(dial.Read(archer, 0, Content.Abilities.Get(Fire), Fire).IsNocked);
        Assert.False(dial.Read(archer, 1, Content.Abilities.Get(Frost), Fire).IsNocked);
    }

    [Fact]
    public void Ability_IsGrey_WithTheStaminaSpentOrShort_DownOrFrozen()
    {
        var frost = Content.Abilities.Get(Frost);
        var archer = Archer();
        Assert.False(AbilityDial.IsBlocked(archer, frost));

        archer.Stamina!.Spend(70); // ne restano 30, la freccia di ghiaccio ne costa 40
        Assert.True(AbilityDial.IsBlocked(archer, frost));
        Assert.False(AbilityDial.IsBlocked(archer, Content.Abilities.Get(Shot)), "l'attacco base non costa: non è mai grigio");

        archer.Stamina.Spend(40);
        Assert.True(archer.Stamina.IsSpent);
        Assert.True(new AbilityDial().Read(archer, 1, frost, null).IsBlocked);

        var frozen = Archer();
        frozen.Statuses.Freeze(3, Status);
        Assert.True(AbilityDial.IsBlocked(frozen, frost));

        var down = Archer();
        down.Health.Lose(down.Health.Max);
        down.Health.Down();
        Assert.True(AbilityDial.IsBlocked(down, frost));
    }

    [Fact]
    public void Ability_Hue_ComesFromItsEffect()
    {
        Assert.Equal(AbilityHue.Fire, AbilityDial.HueOf(Content.Abilities.Get(Fire)));
        Assert.Equal(AbilityHue.Frost, AbilityDial.HueOf(Content.Abilities.Get(Frost)));
        Assert.Equal(AbilityHue.Plain, AbilityDial.HueOf(Content.Abilities.Get(Whirl)));
    }

    private static Combatant Archer() => PlayerCombatants.Create(Id(1), CombatTestContent.Archer, 1, EquipmentBonus.None, Content.Parameters);
}
