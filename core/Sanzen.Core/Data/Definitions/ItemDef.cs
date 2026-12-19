using System.Globalization;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un oggetto, da <c>gioco/dati/oggetti.json</c> (ARCHITETTURA §8.1, T-015): il tipo, la misura nella
/// griglia dell'inventario, quanti ne stanno in una pila (SNZ-198) e i valori che porta. I numeri di un oggetto stanno qui
/// e non in <c>parametri.json</c> (E-3).
/// </summary>
/// <param name="Kind">Il tipo: arma, armatura, pozione, risorsa o prodotto.</param>
public sealed record ItemDef(ItemId Id, ItemKind Kind) : IContentDef<ItemId>
{
    /// <summary>Quanti oggetti uguali stanno in una pila (SNZ-198), almeno 1; armi e armature uno solo.</summary>
    public int MaxStack { get; init; } = 1;

    /// <summary>Quante colonne della griglia dell'inventario occupa (SNZ-198), almeno 1.</summary>
    public int Width { get; init; } = 1;

    /// <summary>Quante righe della griglia dell'inventario occupa (SNZ-198), almeno 1.</summary>
    public int Height { get; init; } = 1;

    /// <summary>Vero se oggetti uguali stanno in una pila sola: il massimo della pila è più di uno. Non è un campo dei dati.</summary>
    public bool Stackable => MaxStack > 1;

    /// <summary>La misura nella griglia, a forma fissa: l'oggetto non si ruota. Non è un campo dei dati.</summary>
    public CellSize Size => new(Width, Height);

    /// <summary>Di un'arma: quanto danno aggiunge a quello del personaggio (≥ 0).</summary>
    public int Damage { get; init; }

    /// <summary>Di un'armatura: quanto toglie a ogni colpo subito (≥ 0).</summary>
    public int DamageReduction { get; init; }

    /// <summary>Di una pozione: quanta vita rimette (≥ 0); la usa la pozione di T-018.</summary>
    public int Heal { get; init; }

    /// <summary>
    /// Di una pozione (SNZ-28): gli effetti che fa a chi la beve, oltre alla cura, con i tipi e i gestori delle abilità
    /// (<c>heal</c>, <c>modifier</c> a tempo); ognuno si valida come in <c>abilita.json</c>. Vuoto per gli altri oggetti.
    /// </summary>
    public IReadOnlyList<EffectDef> Effects { get; init; } = [];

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

    /// <summary>
    /// Di un'arma o di un'armatura (SNZ-209): il posto dell'equipaggiamento in cui si indossa, e solo lì. Un'arma sta nell'arma o nella mano
    /// secondaria, un'armatura in ogni posto fuori dall'arma. Obbligatorio per chi si indossa, assente per gli altri oggetti.
    /// </summary>
    public EquipmentSlot? Slot { get; init; }

    /// <summary>
    /// Di un'arma o di un'armatura (SNZ-209): i pezzi che si vedono sul personaggio quando la indossa, ognuno sul suo socket. Vuoto, non si
    /// vede (il modello per il corpo non c'è ancora).
    /// </summary>
    public IReadOnlyList<WornPieceDef> Wear { get; init; } = [];

    /// <summary>
    /// Di un'arma (SNZ-392): la scena <c>res://scenes/visual/&lt;held&gt;.tscn</c> che, finché la si indossa, prende il posto dell'arma della
    /// classe, in mano e riposta, con gli stessi nomi dei nodi (un arco ha il suo <c>String</c>). Senza, si vede l'arma della classe.
    /// </summary>
    public string? Held { get; init; }

    /// <summary>
    /// Di un'arma o di un'armatura (SNZ-392): i modificatori che porta finché la si indossa, come quelli di una classe
    /// (<c>{ "stat", "kind", "value" }</c>), nella fonte dell'equipaggiamento; il tratto di un pezzo unico. Vuoto per gli altri oggetti.
    /// </summary>
    public IReadOnlyList<StatModifierDef> Modifiers { get; init; } = [];

    /// <summary>
    /// Se va da solo nella grande cassa del gruppo quando si arriva nel suo luogo (SNZ-254): <c>true</c> sì, <c>false</c> mai (un oggetto
    /// importante); senza, lo dice il suo tipo, coi <c>kinds</c> del <c>deposit</c> della cassa in <c>raccolta.json</c>.
    /// </summary>
    public bool? Deposit { get; init; }

    /// <summary>
    /// Di una pozione (SNZ-281, MINIGIOCO_ALCHIMISTA §6.2): il colore del liquido nel calderone, <c>#rrggbb</c>, uno per stadio, da 1 a
    /// <see cref="BrewPhaseDef.MostStages"/>; l'ultimo vale anche per gli stadi in più e per le gocce del distillato. Vuoto, i colori degli
    /// stadi vengono da <c>parametri.json</c> (<c>crafting.handwork.brew.colors</c>).
    /// </summary>
    public IReadOnlyList<string> BrewColors { get; init; } = [];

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

        if (Effects.Count > 0 && Kind != ItemKind.Potion)
        {
            scope.Report("effects", ContentErrorCodes.InvalidValue, "solo una pozione (kind potion) ha degli effetti");
        }

        for (var index = 0; index < Effects.Count; index++)
        {
            var field = $"effects[{index.ToString(CultureInfo.InvariantCulture)}]";
            if (Effects[index] is { } effect)
            {
                effect.Validate(scope, field);
            }
            else
            {
                scope.Report(field, ContentErrorCodes.InvalidValue, "null non è un effetto");
            }
        }

        if (Model is { Length: 0 })
        {
            scope.Report("model", ContentErrorCodes.InvalidValue, "\"\"");
        }

        if (MaxStack < 1)
        {
            scope.Report("maxStack", ContentErrorCodes.OutOfRange, $"{MaxStack} ∉ [1, ∞)");
        }
        else if (Stackable && IsEquipment)
        {
            scope.Report("maxStack", ContentErrorCodes.InvalidValue, "armi e armature non si impilano");
        }

        if (Width < 1)
        {
            scope.Report("width", ContentErrorCodes.OutOfRange, $"{Width} ∉ [1, ∞)");
        }

        if (Height < 1)
        {
            scope.Report("height", ContentErrorCodes.OutOfRange, $"{Height} ∉ [1, ∞)");
        }

        // Un oggetto più grande della griglia non entrerebbe mai nell'inventario.
        if (scope.InventoryGrid is { } grid && (Width > grid.Width || Height > grid.Height))
        {
            scope.Report(Width > grid.Width ? "width" : "height", ContentErrorCodes.OutOfRange, $"{Width}×{Height} non entra nella griglia {grid.Width}×{grid.Height} (inventory.width × inventory.height)");
        }

        // SNZ-209: chi si indossa dice dove, e un'arma sta in una mano.
        if (IsEquipment && Slot is null)
        {
            scope.Report("slot", ContentErrorCodes.MissingField, "un'arma o un'armatura dice in che posto si indossa");
        }
        else if (!IsEquipment && Slot is not null)
        {
            scope.Report("slot", ContentErrorCodes.InvalidValue, "solo armi e armature si indossano");
        }
        else if (Kind == ItemKind.Weapon && Slot is not (EquipmentSlot.Weapon or EquipmentSlot.Offhand))
        {
            scope.Report("slot", ContentErrorCodes.InvalidValue, $"un'arma sta in mano (weapon o offhand), non in {EquipmentSlots.Name(Slot!.Value)}");
        }
        else if (Kind == ItemKind.Armor && Slot == EquipmentSlot.Weapon)
        {
            scope.Report("slot", ContentErrorCodes.InvalidValue, "un'armatura non sta nel posto dell'arma");
        }

        if (Wear.Count > 0 && !IsEquipment)
        {
            scope.Report("wear", ContentErrorCodes.InvalidValue, "solo ciò che si indossa si vede addosso");
        }

        for (var index = 0; index < Wear.Count; index++)
        {
            var field = $"wear[{index.ToString(CultureInfo.InvariantCulture)}]";
            if (Wear[index] is { } piece)
            {
                piece.Validate(scope, field);
            }
            else
            {
                scope.Report(field, ContentErrorCodes.InvalidValue, "null non è un pezzo");
            }
        }

        if (Held is not null && (Held.Length == 0 || Kind != ItemKind.Weapon))
        {
            scope.Report("held", ContentErrorCodes.InvalidValue, Held.Length == 0 ? "\"\"" : "solo un'arma (kind weapon) si vede in mano");
        }

        if (Modifiers.Count > 0 && !IsEquipment)
        {
            scope.Report("modifiers", ContentErrorCodes.InvalidValue, "solo armi e armature portano dei modificatori");
        }

        for (var index = 0; index < Modifiers.Count; index++)
        {
            var field = $"modifiers[{index.ToString(CultureInfo.InvariantCulture)}]";
            if (Modifiers[index] is { } modifier)
            {
                modifier.Validate(scope, field);
            }
            else
            {
                scope.Report(field, ContentErrorCodes.InvalidValue, "null non è un modificatore");
            }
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

        // SNZ-281: i colori del calderone, solo di una pozione, uno per stadio.
        if (BrewColors.Count > 0 && Kind != ItemKind.Potion)
        {
            scope.Report("brewColors", ContentErrorCodes.InvalidValue, "solo una pozione (kind potion) ha i colori del calderone");
        }
        else if (BrewColors.Count > BrewPhaseDef.MostStages)
        {
            scope.Report("brewColors", ContentErrorCodes.OutOfRange,
                $"{BrewColors.Count.ToString(CultureInfo.InvariantCulture)} colori ∉ [1, {BrewPhaseDef.MostStages.ToString(CultureInfo.InvariantCulture)}]: uno per stadio");
        }

        for (var index = 0; index < BrewColors.Count; index++)
        {
            if (!Daylight.IsColor(BrewColors[index]))
            {
                scope.Report($"brewColors[{index.ToString(CultureInfo.InvariantCulture)}]", ContentErrorCodes.InvalidValue, $"'{BrewColors[index]}' ≠ #rrggbb");
            }
        }
    }
}
