using System.Globalization;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions.Trees;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di una classe, da <c>gioco/dati/classi.json</c> (ARCHITETTURA §8.1). Porta i <c>tags</c>
/// (<c>melee</c>, <c>ranged</c>…) con cui le armi e le armature dicono chi le indossa (T-015, §11.6),
/// l'attacco base e i modificatori della classe, una delle fonti delle statistiche (T-018, E-2); le
/// abilità col livello di sblocco le aggiungono le card delle classi (T-019 e T-020), con la loro validazione.
/// </summary>
public sealed record ClassDef(ClassId Id) : IContentDef<ClassId>
{
    /// <summary>La forma di un tag: quella degli ID (ARCHITETTURA §11.2).</summary>
    public const string TagPattern = ContentIdFormat.Pattern;

    /// <summary>I tag della classe, confrontati con <see cref="ItemDef.ClassTags"/>; vuoto se non ne ha.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    /// <summary>L'abilità dell'attacco base (clic sinistro, T-018); senza, la classe non ha attacco base.</summary>
    public AbilityId? BasicAttack { get; init; }

    /// <summary>
    /// I posti abilità di una classe (SNZ-297, docs/ABILITA_CLASSE.md §1): quanti comandi delle abilità ci sono, da <c>ability_1</c> a <c>ability_4</c>
    /// (SNZ-351: R, F, T, G; LB+X, Y, A, B). Quanti ne usa la run lo dicono i dati, <c>combat.abilitySlots</c>.
    /// </summary>
    public const int AbilitySlotCount = 4;

    /// <summary>
    /// Le abilità della classe, in ordine di posto (SNZ-297): la prima va col comando <c>ability_1</c>, la seconda con <c>ability_2</c>; al più
    /// <see cref="AbilitySlotCount"/>, tutte diverse. Le ha ogni personaggio della classe dal livello 1. Vuoto se non ne ha.
    /// </summary>
    public IReadOnlyList<AbilityId> Abilities { get; init; } = [];

    /// <summary>
    /// La scena <c>gioco/scenes/visual/&lt;visual&gt;.tscn</c> coi pezzi che la classe ha addosso (SNZ-5, ARCHITETTURA §7.4); senza, non si
    /// vede niente. Che ci sia lo controlla <c>test-game</c>.
    /// </summary>
    public string? Visual { get; init; }

    /// <summary>Se l'arma che la scena tiene in mano si vede: solo quando l'attacco della classe è fatto per quell'arma.</summary>
    public bool ShowsWeapon { get; init; }

    /// <summary>I modificatori della classe sulle statistiche del personaggio; vuoto se non ne ha.</summary>
    public IReadOnlyList<StatModifierDef> Modifiers { get; init; } = [];

    /// <summary>La parata con lo scudo (SNZ-190): la classe che ce l'ha alza lo scudo col comando <c>shield</c>; <c>null</c> se non para. Vuole <see cref="Stamina"/>.</summary>
    public GuardDef? Guard { get; init; }

    /// <summary>
    /// La stamina (SNZ-246): la spendono gli attacchi della classe e lo scudo; <c>null</c> se non ne ha, e allora i suoi attacchi non costano.
    /// </summary>
    public StaminaDef? Stamina { get; init; }

    /// <summary>
    /// L'albero della classe (SNZ-345, RF-139): i nodi che si sbloccano coi punti di questa classe, nell'ordine del file; vuoto se non ne
    /// ha. La forma è in ARCHITETTURA §8.1; il contenuto lo scrive il game designer.
    /// </summary>
    public IReadOnlyList<ClassNodeDef> Tree { get; init; } = [];

    /// <summary>
    /// La classe madre, per una sottoclasse (SNZ-345, D5 di SNZ-346): i potenziamenti sbloccati nell'albero della madre (e della madre di
    /// lei) valgono anche nelle run fatte con questa. <c>null</c> per una classe base.
    /// </summary>
    public ClassId? Parent { get; init; }

    /// <summary>
    /// L'arma di base della classe (SNZ-350, D-97): chi entra nel dungeon con questa classe senza un'arma adatta la riceve gratis
    /// (<c>ItemRules.GiveClassKit</c>). Va nel posto dell'arma e la classe la porta; <c>null</c> se la classe non ne ha.
    /// </summary>
    public ItemId? BaseWeapon { get; init; }

    /// <summary>
    /// L'armatura di base della classe (SNZ-350, D-97): arriva con l'arma di base, se il suo posto è vuoto. Un pezzo dell'equipaggiamento che non va
    /// nel posto dell'arma, e che la classe porta; <c>null</c> se la classe non ne ha.
    /// </summary>
    public ItemId? BaseArmor { get; init; }

    /// <summary>Quante classi madri si risalgono al più (SNZ-345): la validazione esclude i giri, questo tetto è solo una cintura.</summary>
    public const int MaxLineage = 16;

    /// <summary>Il nodo <paramref name="node"/> dell'albero; <c>null</c> se l'albero non l'ha.</summary>
    public ClassNodeDef? NodeOf(ClassNodeId node)
    {
        for (var index = 0; index < Tree.Count; index++)
        {
            if (Tree[index].Id == node)
            {
                return Tree[index];
            }
        }

        return null;
    }

    public static bool IsValidTag(string? tag) => ContentIdFormat.IsValid(tag);

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        for (var index = 0; index < Tags.Count; index++)
        {
            if (!IsValidTag(Tags[index]))
            {
                scope.Report($"tags[{index}]", ContentErrorCodes.InvalidValue, $"'{Tags[index]}' non è un tag ({TagPattern})");
            }
        }

        if (BasicAttack is { } basicAttack)
        {
            scope.RequireReference(basicAttack, "basicAttack");
        }

        ValidateAbilities(scope);
        for (var index = 0; index < Modifiers.Count; index++)
        {
            Modifiers[index].Validate(scope, $"modifiers[{index}]");
        }

        ValidateParent(scope);
        ValidateBaseKit(scope);
        ClassTreeCheck.Validate(scope, Id, Tree);
        Stamina?.Validate(scope, "stamina");
        if (Guard is { } guard)
        {
            guard.Validate(scope, "guard", Stamina?.Max);
            if (Stamina is null)
            {
                scope.Report("stamina", ContentErrorCodes.MissingField, "lo scudo spende la stamina della classe");
            }
        }
    }

    // SNZ-350: l'arma di base esiste, va nel posto dell'arma e la classe la porta; l'armatura di base esiste, si indossa altrove e la classe la porta.
    private void ValidateBaseKit(ValidationScope scope)
    {
        if (BaseWeapon is { } weapon)
        {
            ValidateBasePiece(scope, weapon, "baseWeapon", slot => slot == EquipmentSlot.Weapon);
        }

        if (BaseArmor is { } armor)
        {
            ValidateBasePiece(scope, armor, "baseArmor", slot => slot != EquipmentSlot.Weapon);
        }
    }

    private void ValidateBasePiece(ValidationScope scope, ItemId id, string field, Func<EquipmentSlot, bool> rightSlot)
    {
        scope.RequireReference(id, field);
        if (scope.ItemOf(id) is not { } item)
        {
            return;
        }

        if (!item.IsEquipment || item.Slot is not { } slot || !rightSlot(slot))
        {
            scope.Report(field, ContentErrorCodes.InvalidValue, $"'{id.Value}' non si indossa in questo posto");
        }
        else if (item.ClassTags.Count > 0 && !item.ClassTags.Any(Tags.Contains))
        {
            scope.Report(field, ContentErrorCodes.InvalidValue, $"'{id.Value}' chiede [{string.Join(", ", item.ClassTags)}], la classe ha [{string.Join(", ", Tags)}]");
        }
    }

    // SNZ-345: la classe madre esiste, non è questa, e risalendo le madri non si torna qui.
    private void ValidateParent(ValidationScope scope)
    {
        if (Parent is not { } parent)
        {
            return;
        }

        if (parent == Id)
        {
            scope.Report("parent", ContentErrorCodes.Cycle, $"{Id.Value} → {Id.Value}");
            return;
        }

        scope.RequireReference(parent, "parent");
        var lineage = new List<ClassId> { Id, parent };
        for (var current = scope.ClassOf(parent); current?.Parent is { } next && lineage.Count <= MaxLineage; current = scope.ClassOf(next))
        {
            lineage.Add(next);
            if (next == Id)
            {
                scope.Report("parent", ContentErrorCodes.Cycle, string.Join(" → ", lineage.Select(each => each.Value)));
                return;
            }
        }
    }

    private void ValidateAbilities(ValidationScope scope)
    {
        if (Abilities.Count > AbilitySlotCount)
        {
            scope.Report("abilities", ContentErrorCodes.OutOfRange, $"{Abilities.Count} abilità, ma i posti sono {AbilitySlotCount}");
            return;
        }

        for (var index = 0; index < Abilities.Count; index++)
        {
            var field = $"abilities[{index.ToString(CultureInfo.InvariantCulture)}]";
            if (Abilities.Take(index).Contains(Abilities[index]))
            {
                scope.Report(field, ContentErrorCodes.InvalidValue, $"'{Abilities[index].Value}' è già in un altro posto");
            }
            else
            {
                scope.RequireReference(Abilities[index], field);
            }
        }
    }
}
