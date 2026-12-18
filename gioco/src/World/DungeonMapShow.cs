using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.UI;

namespace Sanzen.World;

/// <summary>
/// La mappa del dungeon che si scrive esplorando (SNZ-243, D-63, RF-119), nel piano aperto da <see cref="LevelTrial"/>. Chi decide (da soli
/// questo PC, in gruppo l'ospite) guarda ogni <see cref="ObserveSeconds"/> dove sono i giocatori e scrive le zone in cui entrano
/// (<see cref="MatchDungeonMap.Observe"/>); su ogni PC il disegno della mappa del piano, con le frecce dei giocatori, va sulla pergamena
/// (<see cref="MapScroll.Picture"/>), ridisegnato ogni <see cref="PaintSeconds"/> mentre qualcuno la tiene in mano e a ogni cambio della mappa.
/// Dice al personaggio di questo PC che qui la mappa c'è (<see cref="PlayerController.MapHere"/>). Le regole sono di Sanzen.Core
/// (<see cref="FloorChart"/>, <see cref="DungeonCharts"/>); i colori e le misure stanno in <c>dungeon_map.tscn</c>.
/// </summary>
public partial class DungeonMapShow : Node
{
    /// <summary>La scena, con le regolazioni.</summary>
    public const string Scene = "res://scenes/gameplay/dungeon_map.tscn";

    // Si guarda a ogni passo, e il percorso fatto da una stringa allocherebbe ogni volta (CameraCheck).
    private static readonly NodePath MatchPath = "Match";
    private readonly List<MapPlayer> _players = [];
    private readonly List<Vector3> _where = [];
    private ImageTexture? _texture;
    private Image? _sheet;
    private MapLook? _look;
    private double _sinceObserve;
    private double _sincePaint;
    private bool _isStale = true;
    private MatchDungeonMap? _map;

    /// <summary>Ogni quanto, in secondi, chi decide guarda dove sono i giocatori.</summary>
    [Export]
    public double ObserveSeconds { get; set; }

    /// <summary>Ogni quanto, in secondi, si ridisegna la mappa mentre qualcuno la tiene in mano (le frecce si muovono).</summary>
    [Export]
    public double PaintSeconds { get; set; }

    [Export]
    public int Width { get; set; }

    [Export]
    public int Height { get; set; }

    [Export]
    public int Margin { get; set; }

    [Export]
    public int MostCell { get; set; }

    [Export]
    public int Line { get; set; }

    [Export]
    public int Arrow { get; set; }

    [Export]
    public Color Parchment { get; set; }

    [Export]
    public Color Edge { get; set; }

    [Export]
    public Color Ink { get; set; }

    [Export]
    public Color Room { get; set; }

    [Export]
    public Color Corridor { get; set; }

    [Export]
    public Color Secret { get; set; }

    [Export]
    public Color Entrance { get; set; }

    [Export]
    public Color Descent { get; set; }

    [Export]
    public Color Self { get; set; }

    [Export]
    public Color Companion { get; set; }

    /// <summary>Il disegno dell'ultima volta, per le prove; <c>null</c> fuori dai piani.</summary>
    public Image? Painted { get; private set; }

    /// <summary>Le regolazioni del disegno.</summary>
    public MapLook Look => new(Width, Height, Margin, MostCell, Line, Arrow, Parchment, Edge, Ink, Room, Corridor, Secret, Entrance, Descent, Self, Companion);

    private LevelTrial Trial => GetParent<LevelTrial>();

    private TestPlay Place => Trial.GetParent<TestPlay>();

    /// <summary>Il piano aperto, con la forma della sua mappa, o <c>null</c> fuori dai piani: prima la forma, che fuori dai piani non c'è e non alloca.</summary>
    public (string Dungeon, int Floor, FloorChart Chart, Vector3 Corner)? Here =>
        Trial.Level?.Plan.Level.Name is { } name && Trial.Shown is { } shown && Trial.Floors is { Dungeon: { } dungeon } floors
        && floors.ChartOf(name) is { } chart && floors.FloorOf(name) is { } floor
            ? (dungeon, floor, chart, shown.GlobalPosition)
            : null;

    public override void _Ready()
    {
        Place.Player.MapHere = () => Here is not null;
        Place.Player.MapToggled += _ => _isStale = true;
    }

    public override void _PhysicsProcess(double delta)
    {
        var match = Place.GetNodeOrNull<MatchSync>(MatchPath);
        if (!ReferenceEquals(match?.DungeonMap, _map))
        {
            if (_map is not null)
            {
                _map.Changed -= MarkStale;
            }

            _map = match?.DungeonMap;
            if (_map is not null)
            {
                _map.Changed += MarkStale;
            }
        }

        if (Here is not { } here || _map is null)
        {
            MapScroll.Picture = null;
            Painted = null;
            return;
        }

        _sinceObserve += delta;
        if (_sinceObserve >= ObserveSeconds)
        {
            _sinceObserve = 0;
            ObserveFrom(match!, here, _map);
        }

        // Chi la tiene in mano si guarda solo quando è ora di ridisegnare, non a ogni passo.
        _sincePaint += delta;
        if (_isStale || (_sincePaint >= PaintSeconds && AnyHolds(match!)))
        {
            Paint(here, match!);
        }
    }

    // Fuori da _PhysicsProcess: la funzione che cattura <paramref name="here"/> farebbe creare l'oggetto delle variabili catturate a ogni passo,
    // anche fuori dai piani dove qui non si arriva (SNZ-296).
    private void ObserveFrom(MatchSync match, (string Dungeon, int Floor, FloorChart Chart, Vector3 Corner) here, MatchDungeonMap map)
    {
        _where.Clear();
        _where.Add(Place.Player.GlobalPosition - here.Corner);
        _where.AddRange(match.Avatars.Values.Where(IsInstanceValid).Select(avatar => avatar.GlobalPosition - here.Corner));
        map.Observe(here.Dungeon, DungeonFloorPlaces.Week, here.Floor, here.Chart, _where);
    }

    private bool AnyHolds(MatchSync match)
    {
        if (Place.Player.ReadsMap)
        {
            return true;
        }

        foreach (var avatar in match.Avatars.Values)
        {
            if (IsInstanceValid(avatar) && avatar is PlayerAvatar { IsReadingMap: true })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Ridisegna subito la mappa del piano: la usano anche le prove.</summary>
    public void Repaint()
    {
        if (Here is { } here && Place.GetNodeOrNull<MatchSync>(MatchPath) is { } match)
        {
            Paint(here, match);
        }
    }

    private void MarkStale() => _isStale = true;

    private void Paint((string Dungeon, int Floor, FloorChart Chart, Vector3 Corner) here, MatchSync match)
    {
        (_isStale, _sincePaint) = (false, 0);
        var known = match.DungeonMap?.Charts.Known(here.Dungeon, DungeonFloorPlaces.Week, here.Floor) ?? [];
        _players.Clear();
        var self = Place.Player.GlobalPosition - here.Corner;
        _players.Add(new MapPlayer(self.X, self.Z, Place.Player.GlobalRotation.Y, true));
        var own = match.Multiplayer.HasMultiplayerPeer() ? match.Multiplayer.GetUniqueId() : 0;
        foreach (var (peer, avatar) in match.Avatars)
        {
            if (peer == own || !IsInstanceValid(avatar))
            {
                continue;
            }

            var at = avatar.GlobalPosition - here.Corner;
            if (here.Chart.AreaAt(at.X, at.Z) is not null)
            {
                _players.Add(new MapPlayer(at.X, at.Z, avatar.GlobalRotation.Y, false));
            }
        }

        // Un foglio solo e una texture sola, ridisegnati e aggiornati ogni volta (ARCHITETTURA §9.2).
        _look ??= Look;
        _sheet ??= MapPicture.Sheet(_look);
        MapPicture.Paint(_sheet, here.Chart.View(known), _players, _look);
        Painted = _sheet;
        if (_texture is null)
        {
            _texture = ImageTexture.CreateFromImage(_sheet);
        }
        else
        {
            _texture.Update(_sheet);
        }

        MapScroll.Picture = _texture;
    }
}
