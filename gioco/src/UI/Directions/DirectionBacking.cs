using Godot;

namespace Sanzen.UI.Directions;

/// <summary>
/// Il pannello dietro al menu di una direzione (SNZ-194): sta in un <see cref="CenterContainer"/> insieme alle schermate del
/// menu e prende la misura di quella visibile, più il margine <c>margin</c> del tema. Il menu resta com'è: questo gli sta dietro.
/// </summary>
public partial class DirectionBacking : Panel
{
    private static readonly StringName MarginName = "margin";

    public override void _Process(double delta)
    {
        var parent = GetParent();
        for (var i = 0; i < parent.GetChildCount(); i++)
        {
            if (parent.GetChild(i) is Control { Visible: true } shown && shown != this)
            {
                var wanted = shown.Size + (Vector2.One * 2f * GetThemeConstant(MarginName));
                if (CustomMinimumSize != wanted)
                {
                    CustomMinimumSize = wanted;
                }

                return;
            }
        }
    }
}
