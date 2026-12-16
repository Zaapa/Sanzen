using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un oggetto, da <c>gioco/dati/oggetti.json</c> (ARCHITETTURA §8.1, T-015): il tipo, se si
/// impila e i valori che porta. I numeri di un oggetto stanno qui e non in <c>parametri.json</c> (E-3);
/// quanti oggetti stanno in una pila lo dice invece il parametro globale <c>inventory.maxStack</c>.
/// </summary>
/// <param name="Kind">Il tipo: arma, armatura, pozione, risorsa o prodotto.</param>
public sealed record ItemDef(ItemId Id, ItemKind Kind) : IContentDef<ItemId>
{
    /// <summary>Vero se oggetti uguali stanno in un posto solo, fino a <c>inventory.maxStack</c>; armi e armature no.</summary>
    public bool Stackable { get; init; }

    /// <summary>Di un'arma: quanto danno aggiunge a quello del personaggio (≥ 0).</summary>
    public int Damage { get; init; }

    /// <summary>Di un'armatura: quanto toglie a ogni colpo subito (≥ 0).</summary>
    public int DamageReduction { get; init; }

    /// <summary>Di una pozione: quanta vita rimette (≥ 0); la usa la pozione di T-018.</summary>
    public int Heal { get; init; }

    /// <summary>
    /// Di un'arma o di un'armatura: chi la può indossare, come <c>tags</c> delle classi (<c>melee</c>,
    /// <c>ranged</c>…). Basta che la classe ne abbia uno; vuoto vuol dire tutte le classi.
    /// </summary>
    public IReadOnlyList<string> ClassTags { get; init; } = [];

    /// <summary>
    /// Il modello da cui nasce l'icona, <c>asset/modelli/&lt;model&gt;.bbmodel</c> (SNZ-199); senza, l'icona è quella di
    /// ripiego e la prova dei dati lo dice con un avviso.
    /// </summary>
    public string? Model { get; init; }

    /// <summary>Vero per armi e armature, gli oggetti che si indossano.</summary>
    public bool IsEquipment => Kind is ItemKind.Weapon or ItemKind.Armor;

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (Damage < 0)
        {
            scope.Report("damage", ContentErrorCodes.OutOfRange, $"{Damage} ∉ [0, ∞)");
        }
        else if (Damage > 0 && Kind != ItemKind.Weapon)
        {
            scope.Report("damage", ContentErrorCodes.InvalidValue, "solo un'arma (kind weapon) ha il danno");
        }

        if (DamageReduction < 0)
        {
            scope.Report("damageReduction", ContentErrorCodes.OutOfRange, $"{DamageReduction} ∉ [0, ∞)");
        }
        else if (DamageReduction > 0 && Kind != ItemKind.Armor)
        {
            scope.Report("damageReduction", ContentErrorCodes.InvalidValue, "solo un'armatura (kind armor) riduce il danno");
        }

        if (Heal < 0)
        {
            scope.Report("heal", ContentErrorCodes.OutOfRange, $"{Heal} ∉ [0, ∞)");
        }
        else if (Heal > 0 && Kind != ItemKind.Potion)
        {
            scope.Report("heal", ContentErrorCodes.InvalidValue, "solo una pozione (kind potion) cura");
        }

        if (Model is { Length: 0 })
        {
            scope.Report("model", ContentErrorCodes.InvalidValue, "\"\"");
        }

        if (Stackable && IsEquipment)
        {
            scope.Report("stackable", ContentErrorCodes.InvalidValue, "armi e armature non si impilano");
        }

        if (ClassTags.Count > 0 && !IsEquipment)
        {
            scope.Report("classTags", ContentErrorCodes.InvalidValue, "solo armi e armature dicono quali classi le indossano");
        }

        for (var index = 0; index < ClassTags.Count; index++)
        {
            if (!ClassDef.IsValidTag(ClassTags[index]))
            {
                scope.Report($"classTags[{index}]", ContentErrorCodes.InvalidValue, $"'{ClassTags[index]}' non è un tag ({ClassDef.TagPattern})");
            }
        }
    }
}
