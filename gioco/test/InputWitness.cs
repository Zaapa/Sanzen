using Godot;

namespace Sanzen.Tests;

/// <summary>
/// Conta la rotellina del mouse che arriva al gioco, cioè fra gli input che nessuno ha preso prima (SNZ-217): con l'elenco degli inviti
/// aperto non ne deve arrivare nessuna.
/// </summary>
public partial class InputWitness : Node
{
    public int Wheels { get; private set; }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown })
        {
            Wheels++;
        }
    }
}
