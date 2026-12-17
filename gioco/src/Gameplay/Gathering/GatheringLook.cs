using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.World;
using Sanzen.Gameplay.Interactions;
using Sanzen.World;

namespace Sanzen.Gameplay.Gathering;

/// <summary>
/// Come si vede un nodo di risorse o un distruttibile sul suo marcatore (SNZ-34): il pezzo della sua voce di <c>raccolta.json</c> quando
/// è intero, quello consumato o rotto (<see cref="GatheringDef.SpentPiece"/>) quando non lo è; una voce senza quel pezzo mostra
/// l'intero più piccolo e basso, un segnaposto finché non c'è il modello. Ferma chi cammina con le scatole del pezzo che si vede, ma non
/// la camera né i colpi (ARCHITETTURA §7.3). Intero o no lo dice <see cref="GatheringBoard"/>, cioè l'ospite; la chiave viene dal luogo
/// in cui sta (<see cref="GatheringMarkers.KeyOf"/>), uguale su ogni PC.
/// </summary>
public partial class GatheringLook : Node3D
{
    // Il segnaposto del consumato senza un suo pezzo: la stessa figura, schiacciata.
    private static readonly Vector3 SpentScale = new(0.7f, 0.35f, 0.7f);

    // Lo strato «corpi» di project.godot, come i pezzi dei luoghi che fermano chi cammina.
    private const uint BodiesLayer = 1;

    private static readonly double[] WholeCell = [-0.5, 0, -0.5, 0.5, 1, 0.5];

    private GatheringBoard _board = null!;
    private GatheringSpots _choice = null!;
    private ContentDb _content = null!;
    private LevelMarker _marker = null!;
    private (Node3D Figure, StaticBody3D? Body)? _whole;
    private (Node3D Figure, StaticBody3D? Body)? _spent;

    /// <summary>Il luogo e il marcatore; vuota finché non è in un luogo.</summary>
    public string Key { get; private set; } = string.Empty;

    /// <summary>Nodo di minerale, d'erba o distruttibile.</summary>
    public GatheringKind Kind { get; private set; }

    /// <summary>La sua voce di <c>raccolta.json</c>; <c>null</c> se i dati non ne hanno del suo tipo (allora non si vede e non invita).</summary>
    public GatheringDef? Definition { get; private set; }

    /// <summary>Il luogo in cui sta, come lo dicono i personaggi.</summary>
    public string Place { get; private set; } = string.Empty;

    /// <summary>Il luogo costruito in cui sta (SNZ-254: chi vi è dentro è arrivato dalla grande cassa); <c>null</c> finché non è in un luogo.</summary>
    public LevelPlace? Level { get; private set; }

    /// <summary>Se adesso è intero, come lo dice l'ospite; un baule o una grande cassa (SNZ-241) non si rompe, ed è sempre intera.</summary>
    public bool IsWhole => Key.Length > 0 && (Definition is { IsChest: true } || _board.IsWhole(Key));

    /// <summary>L'aspetto del marcatore <paramref name="marker"/>, di tipo <paramref name="kind"/>.</summary>
    public static GatheringLook Create(LevelMarker marker, GatheringKind kind, GatheringBoard board, GatheringSpots choice, ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(marker);
        return new GatheringLook { Name = "Gathering", Kind = kind, _marker = marker, _board = board, _choice = choice, _content = content };
    }

    public override void _EnterTree()
    {
        if (Key.Length == 0 && PlaceOf(this) is { } place)
        {
            Level = place;
            Place = place.Plan.Level.Name;
            Key = GatheringMarkers.KeyOf(Place, _marker);
            Definition = _choice.DefinitionOf(Key, Kind);
            Build();
        }

        if (Key.Length == 0)
        {
            return;
        }

        _board.Changed += OnChanged;
        _board.Show(this);
        Refresh();
    }

    public override void _ExitTree()
    {
        if (Key.Length == 0)
        {
            return;
        }

        _board.Changed -= OnChanged;
        _board.Hide(this);
    }

    private void OnChanged(string key)
    {
        if (key == Key)
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        var whole = IsWhole;
        Show(_whole, whole);
        Show(_spent, !whole);
    }

    private static void Show((Node3D Figure, StaticBody3D? Body)? part, bool visible)
    {
        if (part is not { } shown)
        {
            return;
        }

        shown.Figure.Visible = visible;
        if (shown.Body is { } body)
        {
            body.CollisionLayer = visible ? BodiesLayer : 0;
        }
    }

    private void Build()
    {
        // SNZ-261: un baule è già nel luogo come pezzo (col suo verso e le sue scatole): il marcatore ci mette solo l'invito.
        if (Definition is not { } definition || definition.Kind == GatheringKind.Chest || Figure(definition.Piece, (float)definition.Scale) is not { } whole)
        {
            return;
        }

        _whole = whole;
        if (definition.IsChest)
        {
            return;
        }

        if (definition.SpentPiece is { } spentPiece && Figure(spentPiece, (float)definition.Scale) is { } spent)
        {
            _spent = spent;
        }
        else if (Figure(definition.Piece, (float)definition.Scale) is { } small)
        {
            small.Figure.Scale = SpentScale * (float)definition.Scale;
            small.Body?.QueueFree();
            _spent = (small.Figure, null);
        }
    }

    // Il pezzo, con le scatole che fermano chi cammina, grande «scale» volte (SNZ-254: la grande cassa); null se i dati non lo hanno o non si vede.
    private (Node3D Figure, StaticBody3D? Body)? Figure(PieceId id, float scale)
    {
        if (!_content.Pieces.TryGet(id, out var piece) || PieceLook.Of(piece) is not { } look)
        {
            return null;
        }

        var figure = GameScenes.Instantiate<Node3D>(look.Scene);
        figure.Name = id.Value;
        figure.Scale *= scale;
        AddChild(figure, true);
        if (!piece.BlocksWalk)
        {
            return (figure, null);
        }

        var body = new StaticBody3D { Name = $"{id.Value}_body", CollisionLayer = BodiesLayer, CollisionMask = 0 };
        foreach (var box in piece.Boxes ?? [WholeCell])
        {
            var size = new Vector3((float)(box[3] - box[0]), (float)(box[4] - box[1]), (float)(box[5] - box[2])) * scale;
            var at = new Vector3((float)(box[0] + box[3]), (float)(box[1] + box[4]), (float)(box[2] + box[5])) * (scale / 2f);
            var owner = body.CreateShapeOwner(body);
            body.ShapeOwnerSetTransform(owner, new Transform3D(Basis.Identity, at));
            body.ShapeOwnerAddShape(owner, new BoxShape3D { Size = size });
        }

        AddChild(body, true);
        return (figure, body);
    }

    private static LevelPlace? PlaceOf(Node node)
    {
        for (var parent = node.GetParent(); parent is not null; parent = parent.GetParent())
        {
            if (parent is LevelPlace place)
            {
                return place;
            }
        }

        return null;
    }
}
