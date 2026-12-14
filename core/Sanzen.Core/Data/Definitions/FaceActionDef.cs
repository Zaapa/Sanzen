using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Che faccia fa chi compie un'azione, da <c>gioco/dati/azioni_faccia.json</c> (SNZ-152, ARCHITETTURA §7.4 «La faccia»). Un'azione
/// senza riga non cambia la faccia.
/// </summary>
/// <param name="Id">L'azione, una di <see cref="Actions"/>: chi la riconosce è il codice.</param>
/// <param name="Priority">Fra due azioni insieme si vede quella col numero più alto; a pari numero, l'ultima cominciata.</param>
/// <param name="Faces">Le facce, una dopo l'altra. Un'azione che dura tiene la sua finché non finisce, e da lì conta il tempo.</param>
public sealed record FaceActionDef(FaceActionId Id, int Priority, IReadOnlyList<ActionFaceDef> Faces) : IContentDef<FaceActionId>
{
    /// <summary>Un colpo, di qualsiasi abilità.</summary>
    public static readonly FaceActionId Attack = new("attack");

    /// <summary>Lo scatto.</summary>
    public static readonly FaceActionId Dash = new("dash");

    /// <summary>Un salto di corsa, finché si è per aria.</summary>
    public static readonly FaceActionId RunJump = new("run_jump");

    /// <summary>Una caduta da più di <c>face.highFallMeters</c>, finché si è per aria.</summary>
    public static readonly FaceActionId HighFall = new("high_fall");

    /// <summary>Una pozione bevuta.</summary>
    public static readonly FaceActionId Potion = new("potion");

    /// <summary>Un oggetto raccolto da terra.</summary>
    public static readonly FaceActionId PickUp = new("pick_up");

    /// <summary>Finché la vita non supera <c>face.lowHealthShare</c>.</summary>
    public static readonly FaceActionId LowHealth = new("low_health");

    /// <summary>Le azioni che il gioco riconosce.</summary>
    public static IReadOnlyList<FaceActionId> Actions { get; } = [Attack, Dash, RunJump, HighFall, Potion, PickUp, LowHealth];

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (!Actions.Contains(Id))
        {
            scope.Report("id", ContentErrorCodes.InvalidValue, $"{Id}: nessuna azione si chiama così ({string.Join(", ", Actions)})");
        }

        if (Faces.Count == 0)
        {
            scope.Report("faces", ContentErrorCodes.InvalidValue, "[]");
        }

        for (var index = 0; index < Faces.Count; index++)
        {
            var (expression, seconds) = Faces[index];
            scope.RequireReference(expression, $"faces[{index}].expression");
            if (!(seconds > 0 && double.IsFinite(seconds)))
            {
                scope.Report($"faces[{index}].seconds", ContentErrorCodes.OutOfRange, $"{seconds.ToString(CultureInfo.InvariantCulture)} ∉ (0, ∞)");
            }
        }
    }
}

/// <summary>Una faccia di <see cref="FaceActionDef"/>.</summary>
/// <param name="Expression">L'espressione, di <c>espressioni.json</c>.</param>
/// <param name="Seconds">Per quanto.</param>
public sealed record ActionFaceDef(ExpressionId Expression, double Seconds);
