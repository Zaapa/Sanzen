using Godot;

namespace Sanzen.UI;

/// <summary>
/// La cornice di ferro dietro al menu principale (SNZ-75, tema «Forgia»): sta nel <see cref="CenterContainer"/> insieme alle
/// schermate del menu e prende la misura di quella visibile, più il margine <c>margin</c> del suo tipo nel tema
/// (<c>MenuFrame</c>). Le schermate restano dove sono: la cornice gli sta dietro.
/// </summary>
public partial class MenuFrame : Panel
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
