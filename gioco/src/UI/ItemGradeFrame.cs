using Godot;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.UI;

/// <summary>
/// La cornice del grado di un oggetto (SNZ-272, MINIGIOCO_FABBRO §4.1): un pannello sopra la pila nella griglia e sopra il posto
/// dell'equipaggiamento, col tipo del tema «Forgia» del suo grado, <c>ItemGrade&lt;Grado&gt;</c> (<c>ItemGradeFine</c>). Il Comune ha la cornice di
/// oggi: il suo tipo non disegna niente. Nessuna regola: mostra il grado che riceve.
/// </summary>
public static class ItemGradeFrame
{
    public const string NodeName = "GradeFrame";

    private const string VariationPrefix = "ItemGrade";

    /// <summary>Il tipo del tema della cornice del grado.</summary>
    public static string VariationOf(ItemGrade grade) => VariationPrefix + grade;

    /// <summary>La cornice di <paramref name="grade"/>, alla misura di chi la porta, che non prende il mouse.</summary>
    public static Panel New(ItemGrade grade)
    {
        var frame = new Panel { Name = NodeName, ThemeTypeVariation = VariationOf(grade), MouseFilter = Control.MouseFilterEnum.Ignore };
        frame.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return frame;
    }

    /// <summary>La cornice del grado dentro <paramref name="owner"/>, o <c>null</c>.</summary>
    public static Panel? Of(Node owner) => owner?.GetNodeOrNull<Panel>(NodeName);
}
