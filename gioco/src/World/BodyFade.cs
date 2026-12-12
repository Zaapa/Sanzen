using Godot;

namespace Sanzen.World;

/// <summary>
/// La dissolvenza del corpo del giocatore locale quando la camera gli è addosso (T-067, ARCHITETTURA §7.3):
/// vale per tutto ciò che sta sotto il corpo in quel momento, quindi anche per i moduli e gli oggetti montati
/// sui socket dopo l'apertura della scena.
/// </summary>
public static class BodyFade
{
    /// <summary>Da 0, il corpo è pieno, a 1, non si vede.</summary>
    public static void Show(Node3D body, float transparency)
    {
        body.Visible = transparency < 1f;
        Apply(body, transparency);
    }

    private static void Apply(Node node, float transparency)
    {
        if (node is GeometryInstance3D shape)
        {
            shape.Transparency = transparency;
        }

        foreach (var child in node.GetChildren())
        {
            Apply(child, transparency);
        }
    }
}
