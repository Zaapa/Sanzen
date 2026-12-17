using Sanzen.Core.Common;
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

        for (var index = 0; index < Modifiers.Count; index++)
        {
            Modifiers[index].Validate(scope, $"modifiers[{index}]");
        }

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
}
