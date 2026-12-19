namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// I comandi delle abilità sul controller (SNZ-297, docs/ABILITA_CLASSE.md §1.1, la persona il 18/12, D1): tenendo il dorsale sinistro, X usa
/// l'abilità del posto 0 e Y quella del posto 1, e dalla SNZ-351 A e B quelle dei posti 2 e 3; toccato da solo, il dorsale cambia spalla al
/// rilascio. Col dorsale tenuto quei pulsanti non sono i loro comandi di sempre (interagire, le armi, saltare, scattare), e un pulsante premuto così resta dell'abilità finché non si rilascia, anche se il dorsale si rilascia
/// prima. Qui solo lo stato dei pulsanti: le abilità le decide <see cref="Combat.AbilityService"/>.
/// </summary>
public sealed class AbilityChord
{
    private bool _used;
    private int _claimed; // un bit per posto: i pulsanti premuti col dorsale tenuto e non ancora rilasciati

    /// <summary>Vero mentre il dorsale è tenuto.</summary>
    public bool IsHeld { get; private set; }

    /// <summary>Il dorsale è premuto. L'eco di un dorsale già tenuto non cambia niente.</summary>
    public void Press()
    {
        if (!IsHeld)
        {
            (IsHeld, _used) = (true, false);
        }
    }

    /// <summary>Il dorsale è rilasciato: vero se si cambia spalla, cioè era tenuto e nel frattempo non si è premuto un pulsante delle abilità.</summary>
    public bool Release()
    {
        var swaps = IsHeld && !_used;
        IsHeld = false;
        return swaps;
    }

    /// <summary>Il rilascio del dorsale non arriverà (lo ha preso l'interfaccia, o il gioco si è fermato): finisce senza cambiare spalla.</summary>
    public void Cancel() => IsHeld = false;

    /// <summary>Il pulsante del posto <paramref name="slot"/> è premuto: vero se è l'abilità del posto, cioè il dorsale è tenuto.</summary>
    public bool PressFace(int slot)
    {
        if (!IsHeld)
        {
            return false;
        }

        _used = true;
        _claimed |= Bit(slot);
        return true;
    }

    /// <summary>Il pulsante del posto <paramref name="slot"/> è rilasciato: torna al suo comando di sempre.</summary>
    public void ReleaseFace(int slot) => _claimed &= ~Bit(slot);

    /// <summary>Vero se il pulsante del posto <paramref name="slot"/> adesso è delle abilità, e non del suo comando di sempre.</summary>
    public bool Claims(int slot) => IsHeld || (_claimed & Bit(slot)) != 0;

    private static int Bit(int slot)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(slot);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(slot, 31);
        return 1 << slot;
    }
}
