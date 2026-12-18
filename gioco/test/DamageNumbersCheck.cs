using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Rules.Combat;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-225, dentro <see cref="CombatCheck"/>: il colpo dato al nemico di prova fa comparire sopra di lui il numero coi punti persi,
/// del colore dei nemici, che in meno di un secondo sparisce; i colpi subiti dal personaggio compaiono col colore degli alleati, in corsie diverse,
/// e la pozione bevuta con la sua cura. I valori sono quelli che le regole hanno tolto o reso.
/// </summary>
public static class DamageNumbersCheck
{
    private static readonly Dictionary<DamageNumberKind, string> Types = new()
    {
        [DamageNumberKind.EnemyDamage] = "DamageEnemyLabel",
        [DamageNumberKind.AllyDamage] = "DamageAllyLabel",
        [DamageNumberKind.Heal] = "DamageHealLabel",
        [DamageNumberKind.Parry] = "DamageParryLabel",
        [DamageNumberKind.Dodge] = "DamageDodgeLabel",
        [DamageNumberKind.Burn] = "DamageBurnLabel",
        [DamageNumberKind.Covered] = "DamageCoveredLabel",
    };

    /// <summary>Toglie i numeri a schermo, prima di un colpo da guardare.</summary>
    public static void Clear(TestPlay testPlay) => testPlay.DamageNumbers.Board.Clear();

    /// <summary>
    /// Entro un secondo e mezzo sopra <paramref name="target"/> compare un numero di tipo <paramref name="kind"/>, col testo <paramref name="text"/> e
    /// il tipo del tema del suo colore; con <paramref name="fades"/> anche che sparisca in meno di un secondo. Un colpo dato prima, che arriva a
    /// schermo dopo, può avere il suo numero accanto.
    /// </summary>
    public static async Task<List<string>> One(Node host, TestPlay testPlay, Guid target, DamageNumberKind kind, string text, string what, bool fades = false)
    {
        var failures = new List<string>();
        var numbers = testPlay.DamageNumbers;
        var until = Time.GetTicksMsec() + 1500;
        int slot;
        var seen = "nessun numero";
        while ((slot = Matching(numbers, target, kind, text)) < 0 && Time.GetTicksMsec() < until)
        {
            seen = Describe(numbers, target) ?? seen;
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        if (slot < 0)
        {
            failures.Add($"numeri del danno: {what}, sopra il bersaglio non compare «{text}» ({kind}, {Types[kind]}) ma {seen}");
            return failures;
        }

        if (fades)
        {
            if (numbers.Seconds >= 1)
            {
                failures.Add($"numeri del danno: un numero dura {numbers.Seconds.ToString(CultureInfo.InvariantCulture)} s, non meno di un secondo");
            }

            await host.ToSignal(host.GetTree().CreateTimer(1.0), SceneTreeTimer.SignalName.Timeout);
            if (numbers.Board[slot] is { IsLive: true } still && still.Target == target)
            {
                failures.Add($"numeri del danno: {what}, dopo un secondo il numero è ancora a schermo ({still.Age.ToString("0.00", CultureInfo.InvariantCulture)} s)");
            }
        }

        return failures;
    }

    /// <summary>
    /// Entro un secondo e mezzo sopra <paramref name="target"/> ci sono <paramref name="count"/> numeri di tipo <paramref name="kind"/>, che fanno
    /// <paramref name="total"/> punti, ognuno nella sua corsia.
    /// </summary>
    public static async Task<List<string>> Several(Node host, TestPlay testPlay, Guid target, DamageNumberKind kind, int count, int total, string what)
    {
        var failures = new List<string>();
        var numbers = testPlay.DamageNumbers;
        var until = Time.GetTicksMsec() + 1500;
        while (Count(numbers, target) < count && Time.GetTicksMsec() < until)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        var (sum, lanes, kinds) = (0, new HashSet<int>(), new HashSet<DamageNumberKind>());
        for (var slot = 0; slot < numbers.Board.Capacity; slot++)
        {
            if (numbers.Board[slot] is { IsLive: true } shown && shown.Target == target)
            {
                sum += shown.Number.Value;
                lanes.Add(shown.Lane);
                kinds.Add(shown.Number.Kind);
            }
        }

        if (Count(numbers, target) != count || sum != total || lanes.Count != count || kinds.Count != 1 || !kinds.Contains(kind))
        {
            failures.Add($"numeri del danno: {what}, sopra il bersaglio ci sono {Count(numbers, target)} numeri per {sum} punti in {lanes.Count} corsie ({string.Join(", ", kinds)}), "
                + $"non {count} per {total} in {count} corsie ({kind})");
        }

        return failures;
    }

    private static int Count(DamageNumbers numbers, Guid target)
    {
        var count = 0;
        for (var slot = 0; slot < numbers.Board.Capacity; slot++)
        {
            count += numbers.Board[slot] is { IsLive: true } shown && shown.Target == target ? 1 : 0;
        }

        return count;
    }

    private static int Matching(DamageNumbers numbers, Guid target, DamageNumberKind kind, string text)
    {
        for (var slot = 0; slot < numbers.Board.Capacity; slot++)
        {
            if (numbers.Board[slot] is { IsLive: true } shown && shown.Target == target && shown.Number.Kind == kind && numbers.LabelAt(slot).Text == text
                && numbers.LabelAt(slot).ThemeTypeVariation.ToString() == Types[kind])
            {
                return slot;
            }
        }

        return -1;
    }

    private static string? Describe(DamageNumbers numbers, Guid target)
    {
        var shown = new List<string>();
        for (var slot = 0; slot < numbers.Board.Capacity; slot++)
        {
            if (numbers.Board[slot] is { IsLive: true } number && number.Target == target)
            {
                shown.Add($"«{numbers.LabelAt(slot).Text}» ({number.Number.Kind}, {numbers.LabelAt(slot).ThemeTypeVariation})");
            }
        }

        return shown.Count == 0 ? null : string.Join(", ", shown);
    }
}
