using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.World;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Enemies;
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
/// <para>All'ultimo piano c'è il boss (SNZ-40): i punti con nome della sua sala passano al branco (<see cref="EnemyPack.Points"/>), e quando cade
/// si apre l'uscita, un portale al punto <c>uscita_boss</c> della sala (o dove era il boss), che porta nella città <c>exitTo</c> del bioma,
/// davanti al portale del suo altare (ND-01, <see cref="BackToAltar"/>); la usa chi decide, che in gruppo ci porta tutti. Dall'ingresso del piano
/// 1 si esce allo stesso modo. Dal portale della città si entra nel piano 1 (<see cref="EnterDungeon"/>). Il comando «boss» della console
/// porta alla soglia della sala (<see cref="GoBoss"/>).</para>
/// <para>Portale, discesa e uscita li usa anche un client (SNZ-400): li chiede all'ospite (<see cref="MatchSync.RequestPassage"/>), che guarda se
/// il suo personaggio è a portata di uno di quel tipo, dall'ultima posizione buona, e poi lo usa lui, come se l'avesse usato il suo, portando tutti.
/// Così si entra nel dungeon anche sul server dedicato, dove l'ospite non ha un personaggio.</para>
/// </summary>
public partial class LevelTrial : Node
{
    /// <summary>Il parametro, dopo <c>--</c>: <c>--luogo=casa</c>.</summary>
    public const string Argument = "--luogo=";

    // L'angolo del luogo: un luogo è largo al più 512 m, quindi resta tutto oltre CoveredBelow.
    private const float CornerX = -2000f;

    private const float CoveredBelow = -1000f;

    // Quanto è largo al più un luogo.
    private const float PlaceWidthMost = 512f;

    // Dove si apre un piano del dungeon dopo un altro luogo da provare, o un luogo dopo un piano (SNZ-170): l'altro angolo, perché quello di
    // prima resta ancora un poco. In gruppo l'ospite giudica il passo di chi non è ancora arrivato sul pavimento di prima: se sparisse
    // subito, lo darebbe nel vuoto e lo riporterebbe indietro.
    private const float OtherCornerX = -3000f;
    private const double LingerSeconds = 10.0;

    /// <summary>Il titolo della schermata di un piano, con <c>{floor}</c>.</summary>
    public const string FloorTitleKey = "dungeon.floor.title";

    /// <summary>L'invito della discesa al piano dopo, con <c>{floor}</c>.</summary>
    public const string DescendKey = "interaction.descend";

    /// <summary>L'invito dell'uscita che si apre ucciso il boss, e di quella dell'ingresso del piano 1 (SNZ-40).</summary>
    public const string BossExitKey = "interaction.boss_exit";

    /// <summary>L'invito del portale della città, che porta nel piano 1 del dungeon (ND-01).</summary>
    public const string EnterDungeonKey = "interaction.enter_dungeon";

    /// <summary>La scena del portale dell'uscita (SNZ-40): l'arco di pietra col velo che gira.</summary>
    public const string ExitPortalScene = "res://scenes/visual/amb_portale.tscn";

    // Di quanti passi della fisica si aspetta, dopo aver costruito un piano, prima di farvi nascere qualcosa: i suoi corpi ci devono già essere.
    private const int SettleFrames = 2;

    // Ciò che chi decide ha fatto nascere nel piano aperto: se ne va col piano.
    private readonly List<Node3D> _spawned = [];
    private readonly List<int> _dropped = [];

    // I passaggi del piano aperto (SNZ-400): l'ospite ci misura la portata di chi li chiede. La discesa è quella del piano aperto.
    private readonly List<InteractionSpot> _descents = [];
    private readonly List<InteractionSpot> _exits = [];
    private Action? _descend;

    // Un passaggio chiesto da un client è partito e il luogo dopo non è ancora aperto: le altre richieste si scartano, se no due richieste insieme
    // aprirebbero due volte. Aperto il luogo, le scarta MatchSync.IsGathering finché tutti i portati non sono arrivati, al più per relay.gatherSeconds (SNZ-405).
    private bool _passing;

    // I luoghi di prima che restano ancora un poco (Leave).
    private readonly List<Node3D> _leaving = [];
    private DungeonFloorPlaces? _floors;

    // Dove arriva il personaggio nel prossimo luogo, se non all'inizio (il comando «boss»): una volta sola.
    private Func<LevelPlan, (float X, float Y, float Z)?>? _arriveAt;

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
        if (Match is { } match)
        {
            match.PassageAsked = Decide;
            match.ExtractionAsked = DecideExtraction;
            AskExtraction = place => match.RequestExtraction(place);
        }

        Callable.From(ArriveIfAsked).CallDeferred();
    }

    /// <summary>
    /// Apre il luogo <paramref name="name"/> e ci porta il personaggio. Se non c'è, dice quali ci sono e non fa
    /// nient'altro: il messaggio è il valore restituito, che è <c>null</c> se il luogo si è aperto.
    /// </summary>
    public string? Go(string name) => Go(name, IsFloorOpen);

    // Dal dungeon (SNZ-404) l'ospite porta solo chi è nel dungeon: chi si è estratto resta in città.
    private string? Go(string name, bool fromFloor)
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
            Place.GetNodeOrNull<MatchSync>("Match")?.Gather(name, Arrival!.Value, fromFloor);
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
            // L'ospite riporta il gruppo all'altare (ND-01): il posto che dà sta nella città vera, non in un luogo da provare.
            arrive();
            if (Place.Places is { } places && places.Map.At(Place.Player.GlobalPosition.X) is { } place && place.Name == name)
            {
                places.Prepare(Place.Player.GlobalPosition);
                LeaveShown();
                places.Follow();
                return;
            }

            if (Level?.Plan.Level.Name != name || Shown is null)
            {
                Show(name);
            }

            arrive();
        }

        UnderLoading(name, Enter);
        return true;
    }

    /// <summary>
    /// Dal portale della città si entra nel dungeon (ND-01, D-86): chi decide va al piano 1 e, in gruppo, ci porta tutti, come la discesa. Il
    /// messaggio se non si può, se no <c>null</c>.
    /// </summary>
    public string? EnterDungeon() => Floors?.Floors is { } floors ? Go(floors.PlaceOf(1), fromFloor: false) : "[luogo] i dati non hanno un dungeon";

    // Se il luogo aperto è un piano del dungeon.
    private bool IsFloorOpen => Floors?.FloorOf(Level?.Plan.Level.Name ?? string.Empty) is not null;

    /// <summary>
    /// Dal dungeon si torna davanti al portale dell'altare della città <c>exitTo</c> del bioma (ND-01, D-86): dall'ingresso del piano 1, dall'uscita
    /// dopo il boss e dall'estrazione (SNZ-171). Lo fa chi decide, sotto «Caricamento…» col nome della città: il piano se ne va, il personaggio è
    /// nella città vera (<see cref="GamePlaces"/>), e in gruppo l'ospite ci porta tutti quelli del dungeon, ognuno al suo posto accanto al portale
    /// (chi si è estratto da solo, SNZ-404, è già in città e resta dov'è). Falso se non si può: su un client, o senza la città o il suo portale.
    /// </summary>
    public bool BackToAltar() => Floors?.Biome?.ExitTo is { } town && ToAltarOf(town);

    /// <summary>
    /// Davanti al portale dell'altare della città <paramref name="town"/>, nella città vera (<see cref="GamePlaces"/>), come dal dungeon: lì il
    /// portale invita a scegliere la classe e a entrare (SNZ-416). Lo usa anche «vai» verso una città: aperta come luogo da provare, il suo portale
    /// non porterebbe nel dungeon. Falso se non si può: su un client, o senza la città o il suo portale.
    /// </summary>
    public bool ToAltarOf(string town)
    {
        if (IsClient || Place.Places is not { } places || AltarFront(town) is not { } altar)
        {
            return false;
        }

        var at = altar.At;
        places.Open(altar.Place, () =>
        {
            places.Prepare(at);
            LeaveShown();
            Place.Player.PutBack(at);
            Arrival = at;
            places.Follow();
            GD.Print($"[luogo] dal dungeon all'altare di {altar.Place}, in {altar.Corner.X} {altar.Corner.Y} {altar.Corner.Z} dall'angolo");
            Place.GetNodeOrNull<MatchSync>("Match")?.Gather(altar.Place, at, fromTrialPlaces: true);
        });
        return true;
    }

    // Davanti al portale dell'altare della città exitTo del bioma: il luogo, il punto nel mondo e quello dall'angolo del luogo; null senza.
    private (string Place, Vector3 At, System.Numerics.Vector3 Corner)? AltarFront() => Floors?.Biome?.ExitTo is { } town ? AltarFront(town) : null;

    private (string Place, Vector3 At, System.Numerics.Vector3 Corner)? AltarFront(string town)
    {
        if (Place.Places is not { } places || places.Map.AltarOf(town) is not { } altar)
        {
            return null;
        }

        var point = places.Map.PointOf(altar.Place, altar.At);
        return (altar.Place, new Vector3(point.X, point.Y, point.Z), altar.At);
    }

    // Il piano aperto lascia il posto alla città (ND-01): il suo pavimento resta ancora un poco, come fra due piani, per chi in gruppo non è
    // ancora arrivato; ciò che chi decide vi aveva fatto nascere se ne va subito.
    private void LeaveShown()
    {
        if (Shown is { } before)
        {
            Leave(before);
        }

        (Shown, Level) = (null, null);
        ClearPassages();
        ClearSpawned();
        Place.Enemies.Points = [];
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

        var (x, y, z) = _arriveAt?.Invoke(plan) ?? LevelEntry.Of(plan) ?? throw new InvalidOperationException($"{plan.Level.File}: non c'è un punto in cui stare in piedi.");
        _arriveAt = null;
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
        ClearPassages();
        ClearSpawned();

        // I punti con nome della sala del boss vanno al branco, e l'uscita si apre quando il boss cade (SNZ-40): su ogni PC.
        Place.Enemies.Points = [.. plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Point && marker.Id is not null)
            .Select(marker => (marker.Id!, shown.Position + Foot(marker)))];
        var grates = AddBossGrates(plan, level);
        Place.Enemies.BossEngaged = _ => grates.ForEach(grate => grate.Close());
        Place.Enemies.BossCalmed = _ => grates.ForEach(grate => grate.Open()); // lo scontro è perso: tutto il gruppo KO (SNZ-399)
        Place.Enemies.BossFell = boss =>
        {
            grates.ForEach(grate => grate.Open());
            OpenBossExit(plan, level, shown, boss);
        };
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
            AddEntranceExit(plan, level, number);
            AddRest(plan, level, shown, name);
            if (!IsClient)
            {
                _ = Populate(plan, shown, number);
            }
        }
    }

    private bool IsClient => Match is { IsClient: true };

    // Il percorso una volta sola: un testo diventerebbe ogni volta un NodePath nuovo.
    private static readonly NodePath MatchPath = "Match";

    private MatchSync? Match => Place.GetNodeOrNull<MatchSync>(MatchPath);

    /// <summary>
    /// Il piano del dungeon aperto qui, o rimasto ancora un poco, a cui appartiene la X <paramref name="x"/> del mondo (SNZ-347): il suo nome,
    /// <c>&lt;bioma&gt;/piano_&lt;n&gt;</c>; <c>null</c> fuori dai luoghi da provare e per un luogo che non è un piano. Non crea memoria: si chiede
    /// a ogni passo.
    /// </summary>
    public string? FloorAt(float x)
    {
        if (!Covers(x))
        {
            return null;
        }

        if (Shown is { } shown && Level is { } level && IsOn(shown, x))
        {
            return FloorName(level);
        }

        for (var index = 0; index < _leaving.Count; index++)
        {
            var old = _leaving[index];
            if (IsInstanceValid(old) && IsOn(old, x) && old.GetChildCount() > 0 && old.GetChild(0) is LevelPlace left)
            {
                return FloorName(left);
            }
        }

        return null;
    }

    // Se la X sta sull'angolo di quel luogo: due angoli distano più di un luogo, che è largo al più 512 m.
    private static bool IsOn(Node3D place, float x) => Mathf.Abs(x - place.Position.X - (PlaceWidthMost / 2f)) < Mathf.Abs(OtherCornerX - CornerX) / 2f;

    private string? FloorName(LevelPlace level) => Floors?.FloorOf(level.Plan.Level.Name) is not null ? level.Plan.Level.Name : null;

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

    // Chi decide: i nemici ai punti nemico, con la specie che il piano dice, quanti ne dicono il piano e i giocatori collegati (SNZ-22), e le
    // pile del bottino, per tutti. Dopo che i corpi del piano sono nel mondo, perché chi nasce trovi il pavimento.
    private async System.Threading.Tasks.Task Populate(LevelPlan plan, Node3D shown, int floor)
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
            if (marker.Kind == LevelMarkerKind.Enemy && marker.Id is { } species)
            {
                var born = Place.Enemies.SpawnPoint(new SpeciesId(species), at, 0f, floor);
                _spawned.AddRange(born);
                enemies += born.Count;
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

        GD.Print($"[piani] {plan.Level.Name}: {enemies} nemici e {piles} pile di bottino, con {Place.Enemies.PlayersNow} giocatori collegati");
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

    /// <summary>
    /// Il comando «boss» (SNZ-40): l'ultimo piano del dungeon, col personaggio alla soglia della sala del boss, davanti a lui; in gruppo l'ospite
    /// porta tutti. Il messaggio se non si può, se no <c>null</c>.
    /// </summary>
    public string? GoBoss()
    {
        if (Floors?.Floors is not { } floors || Floors.Biome?.Boss is null)
        {
            return "[luogo] il dungeon non ha un boss";
        }

        _arriveAt = plan => plan.Markers.FirstOrDefault(marker => marker.Kind == LevelMarkerKind.Point && marker.Id == BossPoints.Threshold) is { } door
            ? new PlaceExit(string.Empty, string.Empty, door).Arrival is var at ? (at.X, at.Y, at.Z) : null
            : null;
        var outcome = Go(floors.PlaceOf(floors.Count));
        if (outcome is not null)
        {
            _arriveAt = null;
        }

        return outcome;
    }

    // Il centro della cella di un marcatore, coi piedi, dall'angolo del luogo.
    private static Vector3 Foot(LevelMarker marker) => new(marker.X + 0.5f, marker.Layer - 1f, marker.Z + 0.5f);

    // Ucciso il boss (SNZ-40), su ogni PC: il portale al punto uscita_boss della sala più vicino a lui, o dove era comparso; chi decide ci mette
    // l'invito, che porta tutti all'altare della città exitTo del bioma (ND-01).
    private void OpenBossExit(LevelPlan plan, LevelPlace level, Node3D shown, Enemy boss)
    {
        if (!IsInstanceValid(shown) || !ReferenceEquals(Shown, shown) || Floors?.Biome?.ExitTo is not { } exit
            || level.GetNodeOrNull(nameof(OpenBossExit)) is not null)
        {
            return;
        }

        var near = boss.Home - shown.Position;
        var marker = plan.Markers.Where(one => one.Kind == LevelMarkerKind.Point && one.Id == BossPoints.Exit).OrderBy(one => Foot(one).DistanceSquaredTo(near)).FirstOrDefault()
            ?? plan.Markers.Where(one => one.Kind == LevelMarkerKind.Enemy && one.Id == boss.Species.Id.Value).OrderBy(one => Foot(one).DistanceSquaredTo(near)).FirstOrDefault();
        if (marker is null)
        {
            return;
        }

        var portal = GameScenes.Instantiate<Node3D>(ExitPortalScene);
        portal.Name = nameof(OpenBossExit);
        portal.Position = Foot(marker);
        level.AddChild(portal);
        GD.Print($"[piani] {plan.Level.Name}: il boss è caduto, l'uscita verso {exit} è in {marker.X} {marker.Layer} {marker.Z}");
        AddExit(level, marker, exit);
    }

    // La grata della sala del boss (SNZ-40), su ogni PC: al vano «chiusura» della sala o, senza, alla sua soglia; aperta finché lo scontro non comincia.
    // Dalla SNZ-399 coi due modelli: la copia aperta che il livello ha posato nel vano, e il suo pezzo chiuso.
    private List<BossGrate> AddBossGrates(LevelPlan plan, LevelPlace level)
    {
        var closures = plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Point && marker.Id == BossPoints.Closure && marker.Side is not null).ToList();
        var doors = closures.Count > 0 ? closures
            : [.. plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Point && marker.Id == BossPoints.Threshold && marker.Side is not null)];
        var grates = new List<BossGrate>();
        foreach (var door in doors)
        {
            var cells = door.Cells.ToList();
            var centre = new Vector3((cells.Min(cell => cell.X) + cells.Max(cell => cell.X) + 1) / 2f, door.Layer - 1f, (cells.Min(cell => cell.Z) + cells.Max(cell => cell.Z) + 1) / 2f);
            (PlacedPiece, Core.Data.Definitions.PieceDef)? model = BossGrates.Find(plan, door) is { Piece.Closed: { } closed } open && Place.Play?.Simulation.Content.Pieces is { } pieces
                ? (open, pieces.Get(closed)) : null;
            grates.Add(BossGrate.Add(level, centre, door.Side is LevelSide.East or LevelSide.West, door.Width, model));
        }

        return grates;
    }

    // Dall'ingresso del piano 1 si esce sempre (SNZ-40), allo stesso modo: verso l'altare della città exitTo del bioma (ND-01).
    private void AddEntranceExit(LevelPlan plan, LevelPlace level, int floor)
    {
        if (floor != 1 || Floors?.Biome?.ExitTo is not { } exit || plan.Markers.FirstOrDefault(marker => marker.Kind == LevelMarkerKind.Start) is not { } start)
        {
            return;
        }

        AddExit(level, start, exit);
    }

    // L'invito verso l'altare della città exit (ND-01), al marcatore, come la discesa: chi decide la usa e in gruppo porta tutti; un client la chiede
    // all'ospite (SNZ-400). Anche senza invito (il server dedicato non ha un personaggio) il posto c'è: l'ospite ci misura chi la chiede.
    private void AddExit(LevelPlace level, LevelMarker marker, string exit)
    {
        if (Place.Places?.Map.AltarOf(exit) is null)
        {
            return;
        }

        var spot = InteractionSpot.At(marker, () => TranslationServer.Translate(BossExitKey).ToString(), () => Callable.From(UseExit).CallDeferred());
        level.AddChild(spot);
        _exits.Add(spot);
        if (Shown?.GetNodeOrNull<InteractionInvite>(nameof(InteractionInvite)) is { } invite)
        {
            invite.Spots = [.. invite.Spots, spot];
        }
    }

    private void UseExit()
    {
        if (!AskHost(Passage.Exit))
        {
            BackToAltar();
        }
    }

    // La discesa (il marcatore portale del passaggio) porta al piano dopo: la usa chi decide, che in gruppo ci porta tutti; un client la chiede
    // all'ospite (SNZ-400). Prima di partire è un piano raggiunto per chi era nel piano (SNZ-365), che le quest ascoltano.
    private void AddDescent(LevelPlan plan, LevelPlace level, int floor)
    {
        if (Floors?.Floors?.After(floor) is not { } next)
        {
            return;
        }

        var from = Floors.Floors.PlaceOf(floor);
        var place = Floors.Floors.PlaceOf(next);
        void Descend()
        {
            Place.Play?.Simulation.Deeds.Descend(from, place);
            Go(place);
        }

        _descend = Descend;
        var spots = plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Portal).Select(marker =>
        {
            var spot = InteractionSpot.At(marker, () => Fill(DescendKey, next), () => Callable.From(UseDescent).CallDeferred());
            level.AddChild(spot);
            return spot;
        }).ToList();
        _descents.AddRange(spots);
        if (Shown?.GetNodeOrNull<InteractionInvite>(nameof(InteractionInvite)) is { } invite)
        {
            invite.Spots = [.. invite.Spots, .. spots];
        }
    }

    private void UseDescent()
    {
        if (!AskHost(Passage.Descent))
        {
            _descend?.Invoke();
        }
    }

    // Su un client il passaggio lo chiede all'ospite (SNZ-400): vero se è un client, e allora qui non si fa altro.
    private bool AskHost(Passage passage)
    {
        if (!IsClient)
        {
            return false;
        }

        Match?.RequestPassage(passage);
        return true;
    }

    // Il piano aperto cambia: i suoi passaggi sono altri, e quello chiesto è arrivato.
    private void ClearPassages()
    {
        _descents.Clear();
        _exits.Clear();
        _extractions.Clear();
        _descend = null;
        _passing = false;
    }

    /// <summary>
    /// Sull'ospite (SNZ-400): il client <paramref name="peer"/> chiede di usare <paramref name="passage"/>. Lo usa l'ospite, che porta tutti, se il
    /// personaggio di chi chiede è vivo, in piedi e a portata di un passaggio di quel tipo, dall'ultima posizione buona (la stessa portata
    /// dell'invito, <see cref="InteractionChoice.IsInReach"/>), e se non ne è già partito un altro; se no niente, e una riga nel registro.
    /// </summary>
    public void Decide(int peer, Passage passage)
    {
        if (Match is not { IsHost: true } match)
        {
            return;
        }

        // SNZ-409: in gruppo il portale apre la chiamata all'altare; chi lo chiede di nuovo intanto ha già scelto, o sceglie con la classe.
        if (passage == Passage.Portal && match.Classes is { IsAltarCallOpen: true })
        {
            GD.Print($"[luogo] il passaggio {passage} chiesto dal peer {peer} non si usa: la chiamata all'altare è già aperta");
            return;
        }

        if (WhyNot(match, peer, passage) is { } why)
        {
            GD.Print($"[luogo] il passaggio {passage} chiesto dal peer {peer} non si usa: {why}");
            return;
        }

        if (passage == Passage.Portal && match.Classes is { } classes)
        {
            classes.CallToAltar(peer, () => Use(peer, passage));
            return;
        }

        Use(peer, passage);
    }

    // Sull'ospite: il passaggio chiesto dal peer parte, e porta tutti.
    private void Use(int peer, Passage passage)
    {
        _passing = true;
        GD.Print($"[luogo] il peer {peer} usa il passaggio {passage}: l'ospite porta tutti");
        var refused = passage switch
        {
            Passage.Portal => EnterDungeon(),
            Passage.Descent => DescendHere(),
            _ => BackToAltar() ? null : "[luogo] l'uscita non porta all'altare",
        };
        if (refused is not null)
        {
            _passing = false;
            GD.Print(refused);
        }
    }

    // La discesa del piano aperto, come se l'avesse usata il personaggio di questo PC.
    private string? DescendHere()
    {
        if (_descend is not { } descend)
        {
            return "[luogo] il piano aperto non ha una discesa";
        }

        descend();
        return null;
    }

    // Perché il passaggio chiesto non si usa, o null.
    private string? WhyNot(MatchSync match, int peer, Passage passage)
    {
        if (_passing || match.IsGathering)
        {
            return "un altro passaggio è già partito, e il gruppo non è ancora arrivato";
        }

        if (match.Combat is { } combat && (combat.IsDead(peer) || combat.IsDown(peer)))
        {
            return "da morto o da KO";
        }

        if (match.PositionOf(peer) is not { } at)
        {
            return "non si sa dov'è";
        }

        // SNZ-404: chi si è estratto rientra quando il gruppo è uscito; se no il piano di chi è ancora dentro si chiuderebbe.
        if (passage == Passage.Portal && IsFloorOpen && match.Present.Any(other => other.Peer != peer && match.PositionOf(other.Peer) is { } there && Covers(there.X)))
        {
            return "il gruppo è ancora nel dungeon";
        }

        var centers = passage switch
        {
            Passage.Portal => Place.Places?.PortalCenters ?? [],
            Passage.Descent => CentersOf(_descents),
            _ => CentersOf(_exits),
        };
        var body = at + (Vector3.Up * InteractionSpot.CenterHeight);
        return InteractionChoice.IsInReach(new System.Numerics.Vector3(body.X, body.Y, body.Z), centers, Place.Interactions?.Reach ?? 0f)
            ? null
            : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"lontano, in ({body.X:0.0}, {body.Y:0.0}, {body.Z:0.0}), da {centers.Count} passaggi di quel tipo");
    }

    // I punti da cui si conta la portata dei posti che ci sono ancora.
    internal static List<System.Numerics.Vector3> CentersOf(IEnumerable<InteractionSpot> spots) =>
        [.. spots.Where(spot => IsInstanceValid(spot) && spot.IsInsideTree()).Select(spot => new System.Numerics.Vector3(spot.Center.X, spot.Center.Y, spot.Center.Z))];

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
