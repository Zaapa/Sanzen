using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// Un riquadro con l'anteprima di un pezzo nella schermata del personaggio (SNZ-195): una capigliatura, una barba, una faccia o un
/// vestito, addosso al corpo base coi colori scelti, e sotto il nome. È un pulsante a due stati, come i campioni: quello scelto
/// resta premuto. L'anteprima è un <see cref="SubViewport"/> che si disegna una volta sola, quando il pezzo si veste
/// (<see cref="Wear"/>): fra un cambio di colore e l'altro non si ridisegna e il corpo non lavora a ogni fotogramma. Le misure, la
/// luce e la camera sono della scena; qui si mette solo il pezzo e la sua inquadratura.
/// </summary>
public partial class PieceCard : Button
{
    /// <summary>L'ID della voce.</summary>
    public string PieceId { get; private set; } = string.Empty;

    /// <summary>Quante volte l'anteprima si è vestita e ridisegnata.</summary>
    public int Draws { get; private set; }

    public SubViewport Viewport => GetNode<SubViewport>("Rows/View/Viewport");

    public ModularRig Body => GetNode<ModularRig>("Rows/View/Viewport/Body");

    public Camera3D Camera => GetNode<Camera3D>("Rows/View/Viewport/Camera");

    public Label NameLabel => GetNode<Label>("Rows/Name");

    /// <summary>La voce del riquadro e il suo nome (una chiave di testo, che si traduce da sola).</summary>
    public void SetPiece(string id, string nameKey)
    {
        PieceId = id;
        NameLabel.Text = nameKey;
        TooltipText = nameKey;
    }

    /// <summary>Veste l'anteprima con <paramref name="look"/> e la ridisegna una volta; se ce l'ha già, niente.</summary>
    public void Wear(Wardrobe wardrobe, CharacterAppearance look)
    {
        if (Body.Look == look)
        {
            return;
        }

        wardrobe.Dress(Body, look);
        Hold();
        Viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        Draws++;
    }

    /// <summary>La camera guarda <paramref name="center"/> da davanti, girata di <paramref name="degrees"/>, e ne vede <paramref name="extent"/> metri.</summary>
    public void Frame(Vector3 center, float extent, float degrees)
    {
        var basis = new Basis(Vector3.Up, Mathf.Pi + Mathf.DegToRad(degrees));
        Camera.Transform = new Transform3D(basis, center + (basis.Z * (Camera.Far / 2f)));
        Camera.Size = extent;
        Viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }

    // Il corpo dell'anteprima sta fermo: la faccia non sbatte le palpebre e i capelli non ondeggiano.
    private void Hold()
    {
        Body.GetNode("Face").ProcessMode = ProcessModeEnum.Disabled;
        if (Body.GetNodeOrNull($"Model/Skeleton3D/{HairMotion.NodeName}") is { } hair)
        {
            hair.ProcessMode = ProcessModeEnum.Disabled;
        }
    }
}
