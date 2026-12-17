using System;
using Godot;
using Sanzen.Boot;

namespace Sanzen.World;

/// <summary>
/// Di un piano del dungeon mostra solo le zone che si vedono (SNZ-266, <see cref="Sanzen.Core.Levels.FloorSight"/>): quella del personaggio di
/// questo PC, quella della camera e le zone a non più di <c>dungeon.linksSeen</c> collegamenti di <c>grafica.json</c>. Solo grafica, solo qui:
/// in gruppo ognuno vede le sue stanze, e niente viaggia in rete. Cambia qualcosa solo quando il personaggio o la camera passano di zona.
/// </summary>
public partial class FloorSightShow : Node
{
    private LevelPlace _level = null!;
    private Func<Node3D?> _player = null!;
    private (int? Player, int? Eye, int Links)? _last;

    /// <summary>Il nodo per <paramref name="level"/>, che segue <paramref name="player"/>; da mettere sotto il luogo.</summary>
    public static FloorSightShow For(LevelPlace level, Func<Node3D?> player)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(player);
        return new FloorSightShow { Name = nameof(FloorSightShow), _level = level, _player = player };
    }

    public override void _Process(double delta)
    {
        if (_level.Sight is not { } sight || GraphicsOptions.Data is not { } data || _player() is not { } player || GetViewport().GetCamera3D() is not { } camera)
        {
            return;
        }

        var (at, eye) = (_level.ToLocal(player.GlobalPosition), _level.ToLocal(camera.GlobalPosition));
        (int? Player, int? Eye, int Links) now = (sight.ZoneAt(at.X, at.Z), sight.ZoneAt(eye.X, eye.Z), data.Dungeon.LinksSeen);
        if (_last == now)
        {
            return;
        }

        _last = now;
        _level.ShowZones(sight.Seen([now.Player, now.Eye], now.Links));
    }
}
