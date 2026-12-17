using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Interactions;
using Sanzen.Net;
using Sanzen.UI;

namespace Sanzen.World;

/// <summary>
/// Un luogo qualsiasi di <c>gioco/livelli</c> da provare (SNZ-131): coi comandi di prova, e solo per chi gioca da solo,
/// <c>--luogo=&lt;nome&gt;</c> dopo <c>--</c> costruisce quel luogo, quella stanza o quell'edificio quando si apre la scena di
/// prova, e ci porta il personaggio, al marcatore <c>inizio</c> o in un punto calpestabile (<see cref="LevelEntry"/>), con
/// l'ambiente e la luce del luogo; un edificio, che non ne ha, tiene quelli della scena di prova. Il luogo sta lontano dalla
/// scena di prova e dai campioni (<see cref="StyleSamples"/>), oltre ciò che la camera disegna. Un nome che non c'è scrive
/// nel registro quali ci sono, e si resta nella scena di prova. Le regole sono di Sanzen.Core: qui si costruisce e si mostra.
/// <para>Lo usa anche il comando «vai» della console di prova (SNZ-213, <see cref="DebugCommands"/>): in gruppo lo esegue l'ospite, che va nel
/// luogo e ci porta tutti (<see cref="MatchSync.Gather"/>); il client lo costruisce e poi ci va (<see cref="Follow"/>).</para>
/// <para>Apre anche i piani del dungeon (SNZ-170), col loro nome (<c>&lt;bioma&gt;/piano_&lt;n&gt;</c>): li compone e li mette insieme
/// <see cref="DungeonFloorPlaces"/>, sotto la schermata «Piano N». Chi decide (da soli questo PC, in gruppo l'ospite) fa nascere i nemici ai
/// punti <c>nemico</c> e il bottino ai punti <c>bottino</c>, per tutti, e toglie quelli del piano di prima; dalla discesa porta al piano dopo,
/// e in gruppo ci porta tutti.</para>
/// </summary>
public partial class LevelTrial : Node
{
    /// <summary>Il parametro, dopo <c>--</c>: <c>--luogo=casa</c>.</summary>
    public const string Argument = "--luogo=";

    // L'angolo del luogo: un luogo è largo al più 512 m, quindi resta tutto oltre CoveredBelow.
    private const float CornerX = -2000f;

    private const float CoveredBelow = -1000f;

    // Dove si apre un piano del dungeon dopo un altro luogo da provare, o un luogo dopo un piano (SNZ-170): l'altro angolo, perché quello di
    // prima resta ancora un poco. In gruppo l'ospite giudica il passo di chi non è ancora arrivato sul pavimento di prima: se sparisse
    // subito, lo darebbe nel vuoto e lo riporterebbe indietro.
    private const float OtherCornerX = -3000f;
    private const double LingerSeconds = 10.0;

    /// <summary>Il titolo della schermata di un piano, con <c>{floor}</c>.</summary>
    public const string FloorTitleKey = "dungeon.floor.title";

    /// <summary>L'invito della discesa al piano dopo, con <c>{floor}</c>.</summary>
    public const string DescendKey = "interaction.descend";

    // Di quanti passi della fisica si aspetta, dopo aver costruito un piano, prima di farvi nascere qualcosa: i suoi corpi ci devono già essere.
    private const int SettleFrames = 2;

    // Ciò che chi decide ha fatto nascere nel piano aperto: se ne va col piano.
    private readonly List<Node3D> _spawned = [];
    private readonly List<int> _dropped = [];

    // I luoghi di prima che restano ancora un poco (Leave).
    private readonly List<Node3D> _leaving = [];
    private DungeonFloorPlaces? _floors;

    // Il percorso una volta sola: l'invito lo chiede a ogni fotogramma, e un testo diventerebbe ogni volta un NodePath nuovo (SNZ-34, la prova del dash).
    internal static readonly NodePath PointerControlPath = "PointerControl";

    private TestPlay Place => GetParent<TestPlay>();

    /// <summary>I piani del dungeon, se la partita c'è.</summary>
    public DungeonFloorPlaces? Floors => _floors ??= Place.Play is { } play && Place.Levels is { } levels ? new DungeonFloorPlaces(play.Simulation, levels) : null;

    /// <summary>
    /// Se impostato prima che la scena entri nell'albero, è il nome chiesto al posto della riga di comando: serve alla prova
    /// di livello 2.
    /// </summary>
    public string? RequestedOverride { get; set; }

    /// <summary>Il luogo aperto, con l'ambiente, se ce n'è uno.</summary>
    public Node3D? Shown { get; private set; }

    /// <summary>Il luogo aperto, costruito dal suo <c>.livello</c>.</summary>
    public LevelPlace? Level { get; private set; }

    /// <summary>Dove è arrivato il personaggio, nella scena di prova.</summary>
    public Vector3? Arrival { get; private set; }

    /// <summary>
    /// Se un punto della scena di prova sta dove si aprono i luoghi da provare: lì, senza il parametro, non c'è niente, e chi
    /// riprende la partita da lì ricomincia dal punto d'inizio.
    /// </summary>
    public static bool Covers(float x) => x < CoveredBelow;

    /// <summary>I nomi dei luoghi che si possono aprire: i <c>.livello</c> del gioco, letti all'avvio da tutte le cartelle di <c>gioco/livelli</c>.</summary>
    public IReadOnlyCollection<string> Names => Place.Levels is { } levels ? [.. levels.All.Select(level => level.Name)] : [];

    /// <summary>Il nome chiesto dalla riga di comando, o <c>null</c>.</summary>
    public static string? Requested(IEnumerable<string> arguments) =>
        arguments.Where(argument => argument.StartsWith(Argument, StringComparison.Ordinal) && argument.Length > Argument.Length)
            .Select(argument => argument[Argument.Length..].Trim()).LastOrDefault();

    public override void _Ready()
    {
        // La mappa del dungeon (SNZ-243): si scrive e si disegna nei piani che questo nodo apre.
        AddChild(GameScenes.Instantiate<DungeonMapShow>(DungeonMapShow.Scene));
        Callable.From(ArriveIfAsked).CallDeferred();
    }

    /// <summary>
    /// Apre il luogo <paramref name="name"/> e ci porta il personaggio. Se non c'è, dice quali ci sono e non fa
    /// nient'altro: il messaggio è il valore restituito, che è <c>null</c> se il luogo si è aperto.
    /// </summary>
    public string? Go(string name)
    {
        var levels = Place.Levels ?? throw new InvalidOperationException("La scena di prova non ha i luoghi.");
        if (!Exists(name))
        {
            var known = string.Join(", ", levels.All.Select(level => level.Name).Order(StringComparer.Ordinal));
            var message = $"[luogo] nessun luogo «{name}» in gioco/livelli; ci sono: {known}";
            GD.PrintErr(message);
            return message;
        }

        // In gruppo l'ospite ci porta anche gli altri, ognuno al suo posto accanto a lui; da soli e su un client Gather non fa niente.
        void Open()
        {
            Show(name);
            Place.GetNodeOrNull<MatchSync>("Match")?.Gather(name, Arrival!.Value);
        }

        UnderLoading(name, Open);
        return null;
    }

    /// <summary>
    /// Sul client (SNZ-213): l'ospite porta il gruppo nel luogo <paramref name="name"/>. Lo si costruisce sotto «Caricamento…», se non c'è
    /// già, e poi <paramref name="arrive"/> mette il personaggio al suo posto. Falso se il luogo qui non c'è.
    /// </summary>
    public bool Follow(string name, Action arrive)
    {
        ArgumentNullException.ThrowIfNull(arrive);
        if (!Exists(name))
        {
            return false;
        }

        void Enter()
        {
            if (Level?.Plan.Level.Name != name || Shown is null)
            {
                Show(name);
            }

            arrive();
        }

        UnderLoading(name, Enter);
        return true;
    }

    // Se c'è un luogo con questo nome: un .livello o un piano del dungeon.
    private bool Exists(string name) =>
        Place.Levels is { } levels && (levels.TryGet(name, out _) || Floors?.FloorOf(name) is not null);

    // Sotto «Caricamento…», o sotto «Piano N» per un piano del dungeon.
    private void UnderLoading(string name, Action open)
    {
        if (Floors?.FloorOf(name) is { } floor && Place.UnderLoadingTitled is { } titled)
        {
            titled(open, FloorTitle(floor));
        }
        else if (Place.UnderLoading is { } underLoading)
        {
            underLoading(open);
        }
        else
        {
            open();
        }
    }

    /// <summary>«Piano 2», nella lingua di questo PC.</summary>
    public static string FloorTitle(int floor) => Fill(FloorTitleKey, floor);

    private static string Fill(string key, int floor) =>
        Sanzen.Core.Data.Localization.TextTemplate.Fill(TranslationServer.Translate(key).ToString(), new Dictionary<string, string> { ["floor"] = floor.ToString(System.Globalization.CultureInfo.InvariantCulture) });

    // Dopo che la scena principale ha messo il personaggio dov'era: lo stesso fotogramma in cui apre la scena di prova.
    private void ArriveIfAsked()
    {
        if (!IsInsideTree() || !Place.DebugCommandsEnabled || (RequestedOverride ?? Requested(OS.GetCmdlineUserArgs())) is not { } name)
        {
            return;
        }

        // In una partita ospitata o unita il posto del personaggio è della partita di tutti.
        if (Place.GetNodeOrNull<MatchSync>("Match") is { IsHost: true } or { IsClient: true })
        {
            GD.PrintErr($"[luogo] {Argument}{name} vale solo per chi gioca da solo");
            return;
        }

        Go(name);
    }

    private void Show(string name)
    {
        var floor = Floors?.FloorOf(name);
        // Gli edifici costruiti sui lotti ci sono, come nel luogo della partita (SNZ-238): «vai campo_base» non lo mostra nudo.
        var plan = floor is not null ? Floors!.PlanOf(name) : Place.Levels!.PlanOf(name, Place.Places?.BuiltOn?.Invoke(name));
        if (plan.Level.Kind != LevelKind.Building && !ResourceLoader.Exists(LevelPlace.SurroundingsScene(plan.Level.Surroundings)))
        {
            throw new InvalidOperationException($"{plan.Level.File}: l'ambiente {plan.Level.Surroundings} non c'è.");
        }

        var (x, y, z) = LevelEntry.Of(plan) ?? throw new InvalidOperationException($"{plan.Level.File}: non c'è un punto in cui stare in piedi.");
        var level = LevelPlace.Build(plan, floor is not null ? Floors!.SightOf(name) : null);
        if (level.Sight is not null)
        {
            // Di un piano si disegnano le stanze vicine a questo personaggio (SNZ-266).
            level.AddChild(FloorSightShow.For(level, () => IsInstanceValid(Place.Player) ? Place.Player : null));
        }

        // Un piano non ha manichini: quello di prima può restare un poco, senza due manichini con lo stesso nome.
        var linger = Shown is not null && (floor is not null || Floors?.FloorOf(Level?.Plan.Level.Name ?? string.Empty) is not null);
        var corner = linger && Mathf.IsEqualApprox(Shown!.Position.X, CornerX) ? OtherCornerX : CornerX;

        // Un luogo che resta ancora sull'angolo che si riusa (tre aperture in pochi secondi) se ne va subito: mai due luoghi nello stesso posto.
        foreach (var old in _leaving.Where(old => IsInstanceValid(old) && Mathf.IsEqualApprox(old.Position.X, corner)).ToList())
        {
            Free(old);
        }
        var shown = new Node3D { Name = "TrialPlace", Position = new Vector3(corner, 0f, 0f) };
        shown.AddChild(level);
        Invite(Place, plan, level, shown);
        if (Shown is { } before)
        {
            if (linger)
            {
                Leave(before);
            }
            else
            {
                Place.RemoveChild(before);
                before.QueueFree();
            }
        }

        (Shown, Level) = (shown, level);
        ClearSpawned();
        Place.AddChild(shown);
        Place.Dummies?.Enter(level, "TrialPlace", name);
        Place.Camera.EnterPlace(plan.Level);
        if (plan.Level.Kind != LevelKind.Building)
        {
            UseSurroundings(Place, level);
        }
        else
        {
            Place.GetNode<DayLight>("DayLight").Light(level);
        }

        var arrival = shown.Position + new Vector3(x, y, z);
        Place.Player.GlobalPosition = arrival;
        Arrival = arrival;
        GD.Print($"[luogo] {plan.Level.File}: il personaggio è in {x} {y} {z} dall'angolo{(plan.Start is null ? ", senza il marcatore inizio" : string.Empty)}");
        if (floor is { } number)
        {
            AddDescent(plan, level, number);
            if (!IsClient)
            {
                _ = Populate(plan, shown);
            }
        }
    }

    private bool IsClient => Place.GetNodeOrNull<MatchSync>("Match") is { IsClient: true };

    // Il luogo di prima non si vede più, ma il suo pavimento resta ancora un poco.
    private void Leave(Node3D before)
    {
        before.Name = "TrialPlaceLeaving";
        before.Visible = false;
        _leaving.Add(before);
        GetTree().CreateTimer(LingerSeconds).Timeout += () => Free(before);
    }

    private void Free(Node3D old)
    {
        _leaving.Remove(old);
        if (!IsInstanceValid(old) || old.IsQueuedForDeletion())
        {
            return;
        }

        old.GetParent()?.RemoveChild(old);
        old.QueueFree();
    }

    // Chi decide: i nemici ai punti nemico, con la specie che il piano dice, e le pile del bottino, per tutti. Dopo che i corpi del piano
    // sono nel mondo, perché chi nasce trovi il pavimento.
    private async System.Threading.Tasks.Task Populate(LevelPlan plan, Node3D shown)
    {
        for (var frame = 0; frame < SettleFrames; frame++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        if (!IsInstanceValid(shown) || !ReferenceEquals(Shown, shown))
        {
            return;
        }

        var match = Place.GetNodeOrNull<MatchSync>("Match");
        var (enemies, piles) = (0, 0);
        foreach (var marker in plan.Markers)
        {
            var at = shown.Position + new Vector3(marker.X + 0.5f, marker.Layer - 1f, marker.Z + 0.5f);
            if (marker.Kind == LevelMarkerKind.Enemy && marker.Id is { } species && Place.Enemies.SpawnAt(new SpeciesId(species), at, 0f) is { } enemy)
            {
                _spawned.Add(enemy);
                enemies++;
            }
            else if (marker.Kind == LevelMarkerKind.Loot && marker.Id is { } item && match is not null)
            {
                var pile = new ItemPile(Guid.NewGuid(), new ItemId(item), marker.Count);
                if (match.SpawnEntity(GroundItem.Kind, match.FloorUnder(at), 0f, true, CharacterWire.PileToText(pile)) is var id and > 0)
                {
                    _dropped.Add(id);
                    piles++;
                }
            }
        }

        GD.Print($"[piani] {plan.Level.Name}: {enemies} nemici e {piles} pile di bottino");
    }

    // Chi decide toglie ciò che aveva fatto nascere nel luogo di prima: i luoghi da provare stanno tutti nello stesso posto.
    private void ClearSpawned()
    {
        if (Place.GetNodeOrNull<MatchSync>("Match") is { } match && !IsClient)
        {
            foreach (var enemy in _spawned.Where(IsInstanceValid))
            {
                match.RemoveEntity(enemy);
            }

            foreach (var id in _dropped)
            {
                match.RemoveEntity(id);
            }
        }

        _spawned.Clear();
        _dropped.Clear();
    }

    // La discesa (il marcatore portale del passaggio) porta al piano dopo: la usa chi decide, che in gruppo ci porta tutti.
    private void AddDescent(LevelPlan plan, LevelPlace level, int floor)
    {
        if (IsClient || Floors?.Floors?.After(floor) is not { } next || Shown?.GetNodeOrNull<InteractionInvite>(nameof(InteractionInvite)) is not { } invite)
        {
            return;
        }

        var place = Floors.Floors.PlaceOf(next);
        var spots = plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Portal).Select(marker =>
        {
            var spot = InteractionSpot.At(marker, () => Fill(DescendKey, next), () => Callable.From(() => Go(place)).CallDeferred());
            level.AddChild(spot);
            return spot;
        }).ToList();
        invite.Spots = [.. invite.Spots, .. spots];
    }

    // Le interazioni del luogo (SNZ-30), coi loro posti nel luogo e l'invito del personaggio di questo PC, che se ne va col luogo;
    // anche nei luoghi campione di F7 (SNZ-34: la raccolta del campo campione).
    internal static void Invite(TestPlay place, LevelPlan plan, LevelPlace level, Node3D shown)
    {
        if (place.Interactions is not { } interactions)
        {
            return;
        }

        var invite = GameScenes.Instantiate<InteractionInvite>(InteractionInvite.Scene);
        invite.Spots = interactions.Place(plan, level);
        (invite.Player, invite.Camera, invite.Reach) = (place.Player, place.Camera, interactions.Reach);
        invite.CanAct = () => place.GetNodeOrNull<PointerControl>(PointerControlPath) is not { IsScreenOpen: true } && !place.PlayerCombat.IsDead && !place.PlayerCombat.IsDown && place.OffersRescue?.Invoke() != true;
        shown.AddChild(invite);
    }

    // Un luogo ha un ambiente e un sole soli: i suoi prendono il posto di quelli della scena di prova.
    internal static void UseSurroundings(TestPlay place, LevelPlace level)
    {
        var surroundings = GameScenes.Instantiate<Node3D>(LevelPlace.SurroundingsScene(level.Plan.Level.Surroundings));
        place.GetNode<WorldEnvironment>("WorldEnvironment").Environment = surroundings.GetNode<WorldEnvironment>("WorldEnvironment").Environment;
        var sun = place.GetNode<DirectionalLight3D>("Sun");
        var own = surroundings.GetNodeOrNull<DirectionalLight3D>("Sun");
        sun.Visible = own is not null;
        if (own is not null)
        {
            (sun.Basis, sun.LightColor, sun.LightEnergy) = (own.Basis, own.LightColor, own.LightEnergy);
        }

        surroundings.Free();
        var daylight = place.GetNode<DayLight>("DayLight");
        daylight.TakePlace();
        daylight.Light(level);
        var graphics = place.GetNode<LocationGraphics>("Graphics");
        graphics.InDungeon = level.Plan.Level.Kind.IsDungeonRoom();
        graphics.Apply();
    }
}
