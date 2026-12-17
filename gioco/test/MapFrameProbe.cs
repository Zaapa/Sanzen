using Godot;
using Sanzen.Gameplay;

namespace Sanzen.Tests;

// Per ogni fotogramma, a fine fotogramma: se la pergamena si vede e dove sta, nel sistema della camera.
public sealed partial class MapFrameProbe : Node
{
    private Vector3? _last;

    public Camera3D Camera { get; init; } = null!;

    public MapScroll Scroll { get; init; } = null!;

    public int Hidden { get; private set; }

    public float Worst { get; private set; }

    public override void _Process(double delta)
    {
        Hidden += Scroll.IsVisibleInTree() ? 0 : 1;
        var local = Camera.GlobalTransform.AffineInverse() * Scroll.MapCenter.Origin;
        if (_last is { } before)
        {
            Worst = Mathf.Max(Worst, (local - before).Length());
        }

        _last = local;
    }
}
