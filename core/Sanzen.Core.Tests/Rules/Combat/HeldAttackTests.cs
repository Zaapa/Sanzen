using Sanzen.Core.Rules.Combat;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// SNZ-221: tenendo premuto l'attacco i colpi proseguono da soli, uno ogni combat.heldAttackSeconds (0,7 s nei parametri di prova); rilasciando la
// sequenza finisce; scudo, scatto e ciò che toglie il comando la interrompono; un colpo che le regole non lasciano partire si richiede per
// combat.heldAttackWindowSeconds (0,2 s), poi la sequenza si ferma.
public class HeldAttackTests
{
    private const double Frame = 0.01;

    // Un giocatore che preme e tiene premuto per heldFor secondi, poi rilascia; i colpi partono se canStrike lo dice (le regole di sempre). Il clic
    // chiede il primo colpo subito, come fa il nodo. Ritorna gli istanti dei colpi partiti.
    private static List<double> Play(double heldFor, double total, Func<double, bool>? canStrike = null, Func<double, bool>? isFree = null)
    {
        canStrike ??= _ => true;
        isFree ??= _ => true;
        var held = new HeldAttack(Content.Parameters.Combat);
        var strikes = new List<double>();
        held.Press();
        if (canStrike(0))
        {
            held.Struck();
            strikes.Add(0);
        }

        for (var step = 1; step * Frame <= total + 1e-9; step++)
        {
            var now = step * Frame;
            if (held.Step(Frame, isHeld: now <= heldFor + 1e-9, isFree(now)) && canStrike(now))
            {
                held.Struck();
                strikes.Add(now);
            }
        }

        return strikes;
    }

    [Fact]
    public void Step_WhileHeld_StrikesAgainAtTheRhythm()
    {
        var strikes = Play(heldFor: 2.2, total: 2.2);

        Assert.Equal([0, 0.7, 1.4, 2.1], strikes.Select(at => Math.Round(at, 2)));
    }

    [Fact]
    public void Step_AfterAStrikeWithTheStaminaSpent_TheNextIsDueSlowdownTimesLater()
    {
        // SNZ-246: con la stamina finita si continua, più piano (combat.spentSlowdown, 3 nei parametri di prova).
        var held = new HeldAttack(Content.Parameters.Combat);
        held.Press();
        held.Struck(slowdown: 3);
        var due = 0.0;
        for (var step = 1; step <= 300 && due == 0; step++)
        {
            due = held.Step(Frame, isHeld: true, isFree: true) ? step * Frame : 0;
        }

        Assert.Equal(2.1, due, 6);
    }

    [Fact]
    public void Step_AClick_IsOneStrike()
    {
        var strikes = Play(heldFor: 0.05, total: 3);

        Assert.Equal([0.0], strikes);
    }

    [Fact]
    public void Step_Releasing_EndsTheSequenceAndItDoesNotComeBack()
    {
        var held = new HeldAttack(Content.Parameters.Combat);
        held.Press();
        held.Struck();
        var whileHeld = held.Step(0.5, isHeld: true, isFree: true);
        var released = held.Step(0.1, isHeld: false, isFree: true);
        var heldAgain = held.Step(0.5, isHeld: true, isFree: true);

        Assert.False(whileHeld);
        Assert.False(released);
        Assert.False(heldAgain);
        Assert.False(held.IsOn);
    }

    [Fact]
    public void Step_ShieldOrDash_StopsTheSequenceUntilPressedAgain()
    {
        var strikes = Play(heldFor: 5, total: 5, isFree: now => now is < 1.0 or > 1.1);

        Assert.Equal([0, 0.7], strikes.Select(at => Math.Round(at, 2)));
    }

    [Fact]
    public void Press_AfterAStop_StartsAgainAtOnce()
    {
        var held = new HeldAttack(Content.Parameters.Combat);
        held.Press();
        held.Struck();
        held.Step(0.1, isHeld: true, isFree: false);
        held.Press();
        var due = held.Step(Frame, isHeld: true, isFree: true);

        Assert.True(held.IsOn);
        Assert.True(due);
    }

    [Fact]
    public void Step_AStrikeNotYetAllowed_IsAskedAgainWithinTheWindow()
    {
        // Le regole lo lasciano partire solo da 0,85 s: 0,15 dopo il ritmo, dentro la finestra di 0,2.
        var strikes = Play(heldFor: 1.0, total: 2, canStrike: now => now is 0 or >= 0.85);

        Assert.Equal([0, 0.85], strikes.Select(at => Math.Round(at, 2)));
    }

    [Fact]
    public void Step_AStrikeRefusedPastTheWindow_StopsTheSequence()
    {
        // Senza più fiato, o barcollando, per più della finestra: la sequenza si ferma, anche se poi il colpo potrebbe partire.
        var strikes = Play(heldFor: 4, total: 4, canStrike: now => now is 0 or >= 1.0);

        Assert.Equal([0.0], strikes);
    }

    [Fact]
    public void Step_AClickThatDidNotStrike_IsAskedOnlyWhileHeld()
    {
        var quick = Play(heldFor: 0.02, total: 1, canStrike: now => now >= 0.1);
        var kept = Play(heldFor: 0.5, total: 0.5, canStrike: now => now >= 0.1);

        Assert.Empty(quick);
        Assert.Equal([0.1], kept.Select(at => Math.Round(at, 2)));
    }

    [Fact]
    public void Step_WithoutAPress_AsksNothing()
    {
        var held = new HeldAttack(Content.Parameters.Combat);

        Assert.False(held.Step(5, isHeld: true, isFree: true));
        Assert.False(held.IsOn);
    }
}
