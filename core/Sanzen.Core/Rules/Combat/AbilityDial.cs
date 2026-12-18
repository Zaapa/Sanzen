using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Combat;

/// <summary>Il colore di un'abilità nell'HUD (SNZ-302): quello del bordo della freccia incoccata e del ripiego senza icona, dal suo effetto.</summary>
public enum AbilityHue
{
    /// <summary>Né fuoco né ghiaccio: la brace del tema.</summary>
    Plain,

    /// <summary>Brucia (un effetto <c>burn</c>): arancio.</summary>
    Fire,

    /// <summary>Congela (un effetto <c>freeze</c>): azzurro.</summary>
    Frost,
}

/// <summary>Come si mostra adesso l'icona di un'abilità di un posto (SNZ-302, docs/ABILITA_CLASSE.md §7).</summary>
/// <param name="Shade">La parte della ricarica che resta, da 1 a 0: l'ombra che cala dall'alto in basso.</param>
/// <param name="SecondsLeft">I secondi interi che mancano alla fine della ricarica; 0 se è pronta.</param>
/// <param name="IsBlocked">Adesso non partirebbe anche senza ricarica (stamina finita o che non basta, a terra, morti, congelati): grigia.</param>
/// <param name="IsNocked">È la freccia incoccata: il bordo acceso del suo colore.</param>
public readonly record struct AbilityLook(double Shade, int SecondsLeft, bool IsBlocked, bool IsNocked);

/// <summary>
/// Le icone delle abilità dei posti di chi gioca (SNZ-302): la ricarica che cala, i secondi, grigia se non partirebbe, accesa se incoccata. Le regole
/// sono quelle di <see cref="AbilityService"/> (SNZ-297) e di <see cref="ArrowNock"/> (SNZ-301); qui solo come si vedono. Una per HUD, riusata.
/// </summary>
public sealed class AbilityDial
{
    private readonly Drain[] _drains = [.. Enumerable.Range(0, ClassDef.AbilitySlotCount).Select(_ => new Drain())];

    /// <summary>Il colore di <paramref name="ability"/>: dal suo effetto, mai dal suo nome (§11.1, E-1).</summary>
    public static AbilityHue HueOf(AbilityDef ability)
    {
        ArgumentNullException.ThrowIfNull(ability);
        foreach (var effect in ability.Effects)
        {
            switch (effect)
            {
                case BurnEffectDef:
                    return AbilityHue.Fire;
                case FreezeEffectDef:
                    return AbilityHue.Frost;
            }
        }

        return AbilityHue.Plain;
    }

    /// <summary>Vero se <paramref name="ability"/> adesso non partirebbe per <paramref name="owner"/> anche senza ricarica.</summary>
    public static bool IsBlocked(Combatant owner, AbilityDef ability)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(ability);
        return owner.Health.IsDead || owner.Health.IsDown || owner.Statuses.IsFrozen
            || (ability.StaminaCost > 0 && owner.Stamina is { } pool && !pool.Affords(ability.StaminaCost));
    }

    /// <summary>L'icona del posto <paramref name="slot"/> (da 0), con <paramref name="ability"/> e la freccia incoccata <paramref name="nocked"/>.</summary>
    public AbilityLook Read(Combatant owner, int slot, AbilityDef ability, AbilityId? nocked)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(ability);
        ArgumentOutOfRangeException.ThrowIfNegative(slot);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(slot, _drains.Length);
        var remaining = owner.Abilities.RemainingCooldown(ability.Id);
        var shade = _drains[slot].Fill(remaining);
        return new AbilityLook(shade, shade > 0 ? (int)Math.Ceiling(remaining - 1e-9) : 0, IsBlocked(owner, ability), nocked == ability.Id);
    }
}
