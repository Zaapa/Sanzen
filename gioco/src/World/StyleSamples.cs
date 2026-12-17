using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Levels;
using Sanzen.Gameplay.Interactions;
using Sanzen.Net;
using Sanzen.UI;

namespace Sanzen.World;

/// <summary>
/// I due luoghi campione di SNZ-6, per giudicare lo stile dei pezzi d'ambiente, costruiti dai loro <c>.livello</c> (SNZ-108);
/// accanto al campo c'è la piazza con gli edifici in cui si entra (SNZ-109). Sono un comando di prova della scena di prova, che si toglie quando
/// i luoghi veri ci sono. <see cref="CampKey"/> porta il personaggio nell'angolo del campo base,
/// <see cref="DungeonKey"/> nella stanza del dungeon; stanno lontano dalla scena di prova, oltre ciò che la camera
/// disegna, e ognuno ha la sua luce. Chi riprende la partita da uno dei due lo ritrova. <see cref="PhotoKey"/> salva
/// nella cartella dei salvataggi ciò che si vede e un resoconto, per mandarli a chi sviluppa.
/// <para>In gruppo (SNZ-130) i due tasti li ha chi ospita, e portano tutti: l'ospite va all'inizio, e <see cref="MatchSync.Gather"/> mette
/// ognuno degli altri al suo posto libero accanto a lui; il client costruisce il luogo e poi ci va. Chi entra dopo, o rientra, arriva dove sta
/// il gruppo. Su un client i due tasti mostrano un avviso, <see cref="HostDecidesKey"/>.</para>
/// </summary>
public partial class StyleSamples : Node
{
    public const Key CampKey = Key.F7;
    public const Key DungeonKey = Key.F6;

    /// <summary>La foto dello schermo e il resoconto, in ogni punto della scena di prova.</summary>
    public const Key PhotoKey = Key.F12;

    /// <summary>
    /// Con i comandi di prova: apre da sé la scena di prova e i due luoghi, scrive il resoconto e chiude, con codice 1 se
    /// qualcosa manca. Lo usa <c>strumenti/build</c>: ciò che l'esportazione perde si vede solo nell'eseguibile.
    /// </summary>
    public const string CheckArgument = "--style-samples-check";

    /// <summary>L'avviso a chi si è unito e preme <see cref="CampKey"/> o <see cref="DungeonKey"/>: decide chi ospita.</summary>
    public const string HostDecidesKey = "debug.samples.host_decides";

    public const string CampLevel = "campo_campione";
    public const string DungeonLevel = "dungeon_campione";

    /// <summary>La piazza campione, in fondo al sentiero del campo.</summary>
    public const string SquareLevel = "piazza_campione";

    // Le superfici che fanno luce e si muovono.
    private static readonly string[] MovingLights = ["amb_torcia_emissivo", "amb_torcia_palo_emissivo", "amb_fuoco_emissivo", "amb_portale_emissivo"];

    private const float CampX = 200f;
    private const float DungeonX = 400f;

    // Da qui ci sono i luoghi del gioco (SNZ-24).
    private const float PlacesFrom = 1000f;

    // Dove sta l'angolo di ogni luogo: il mezzo del campo è nell'origine del campione, quello del dungeon è l'angolo della stanza.
    private static readonly Vector3 CampCorner = new(-15f, 0f, -15f);
    private static readonly Vector3 DungeonCorner = new(-1f, 0f, -1f);

    // La piazza comincia dove il campo finisce, e il suo selciato continua il sentiero.
    private static readonly Vector3 SquareCorner = new(-28f, 0f, 15f);

    private TestPlay Place => GetParent<TestPlay>();

    /// <summary>Il luogo campione in cui si è, se si è in uno.</summary>
    public Node3D? Shown { get; private set; }

    /// <summary>Il luogo campione in cui si è, costruito dal suo <c>.livello</c>.</summary>
    public LevelPlace? Level { get; private set; }

    /// <summary>I blocchi di pezzi di ciò che si vede: del luogo e, accanto al campo, della piazza.</summary>
    public IEnumerable<PieceBlock> Blocks() => Shown?.GetChildren().OfType<LevelPlace>().SelectMany(place => place.Blocks()) ?? [];

    /// <summary>Se un punto della scena di prova sta in un luogo campione: senza i comandi di prova lì non c'è niente.</summary>
    public static bool Covers(float x) => x is > CampX / 2f and < PlacesFrom;

    /// <summary>Fa il controllo di <see cref="CheckArgument"/>, se la riga di comando lo chiede.</summary>
    public static async void CheckIfAsked(Main main)
    {
        var arguments = OS.GetCmdlineUserArgs();
        if (!arguments.Contains(CheckArgument) || !arguments.Contains(TestPlay.DebugCommandsArgument))
        {
            return;
        }

        var tree = main.GetTree();
        await main.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        main.StartTestPlay();
        var samples = main.World.GetChild(0).GetNode<StyleSamples>("StyleSamples");
        var missing = 0;
        foreach (var dungeon in new[] { false, true })
        {
            await main.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            samples.Go(dungeon);
            GD.Print(samples.Report());
            missing += samples.Level?.Name != (dungeon ? DungeonLevel : CampLevel) ? 1 : 0;
            missing += samples.Missing().Count + samples.StillParts().Count;
        }

        missing += await HairSample.Faults(main, samples.Place.Camera);
        GD.Print(missing == 0 ? "[campioni] completi" : $"[campioni] incompleti: {missing}");
        tree.Quit(missing == 0 ? 0 : 1);
    }

    /// <summary>I gruppi di copie del luogo aperto che non si vedono, e perché.</summary>
    public List<string> Missing() =>
        [.. from block in Blocks() let why = block.Missing() where why is not null select $"{block.Name} non si vede: {why}"];

    /// <summary>
    /// Le chiome, le fiamme e le particelle del luogo aperto a cui manca ciò che le muove o le colora (le chiome del campo
    /// stanno coi blocchi, e le guarda <see cref="Missing"/>). Si riconoscono dal nome della superficie, che è quello della
    /// texture; le altre luci dipinte (vetri, bocce, cristalli) stanno ferme.
    /// </summary>
    public List<string> StillParts()
    {
        // Ogni luogo ha almeno una torcia: senza fiamme o scintille da guardare il controllo non direbbe niente.
        var still = new List<string>();
        if (MovingSurfaces().Count == 0 || Particles().Count == 0)
        {
            still.Add("non si trovano le fiamme o le scintille");
        }

        foreach (var (mesh, surface) in MovingSurfaces())
        {
            if (mesh.GetActiveMaterial(surface) is not ShaderMaterial { Shader: { } shader } material || shader.GetShaderUniformList().Count == 0 || material.GetShaderParameter("colori").AsGodotObject() is not Texture2D)
            {
                still.Add($"{mesh.GetParent().Name}/{((ArrayMesh)mesh.Mesh).SurfaceGetName(surface)} non ha il suo shader");
            }
        }

        foreach (var particles in Particles())
        {
            if (particles.ProcessMaterial is not ParticleProcessMaterial || particles.DrawPass1 is not PrimitiveMesh { Material: not null } || particles.Amount == 0)
            {
                still.Add($"{particles.GetParent().Name}/{particles.Name} non ha di che disegnare");
            }
        }

        return still;
    }

    private List<(MeshInstance3D Mesh, int Surface)> MovingSurfaces() =>
        [.. from mesh in Shown?.FindChildren("Mesh", nameof(MeshInstance3D), true, false).Cast<MeshInstance3D>() ?? []
            from surface in Enumerable.Range(0, mesh.Mesh.GetSurfaceCount())
            where mesh.Mesh is ArrayMesh named && (named.SurfaceGetName(surface).EndsWith("_chioma", StringComparison.Ordinal) || MovingLights.Contains(named.SurfaceGetName(surface)))
            select (mesh, surface)];

    private List<GpuParticles3D> Particles() =>
        Shown?.FindChildren("*", "GPUParticles3D", true, false).Cast<GpuParticles3D>().ToList() ?? [];

    /// <summary>Dove si è, con quale grafica, e che cosa c'è da disegnare.</summary>
    public string Report()
    {
        var camera = Place.GetNode<Camera3D>("ThirdPersonCamera");
        var text = new StringBuilder()
            .AppendLine($"[campioni] luogo {Shown?.Name ?? "scena di prova"}, personaggio {Place.Player.GlobalPosition}, camera {camera.GlobalPosition} verso {-camera.GlobalBasis.Z}, fino a {camera.Far} m")
            .AppendLine($"[campioni] scheda video {RenderingServer.GetVideoAdapterName()}, grafica {GraphicsOptions.Settings.Level}, {Engine.GetFramesPerSecond()} fotogrammi/s, {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} chiamate, {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)} primitive");
        foreach (var piece in Blocks().GroupBy(block => block.Piece.Id.Value))
        {
            text.AppendLine($"[campioni] {piece.Key}: {piece.Sum(block => block.Copies)} copie in {piece.Count()} blocchi, visibili {piece.Sum(block => block.Multimesh.VisibleInstanceCount < 0 ? block.Copies : block.Multimesh.VisibleInstanceCount)}");
        }

        foreach (var missing in Missing())
        {
            text.AppendLine($"[campioni] {missing}");
        }

        var particles = Particles().Where(one => one.IsVisibleInTree()).ToList();
        text.AppendLine($"[campioni] si muovono {MovingSurfaces().Count} chiome e fiamme, {particles.Sum(one => (int)(one.Amount * one.AmountRatio))} particelle in {particles.Count} gruppi");
        foreach (var still in StillParts())
        {
            text.AppendLine($"[campioni] {still}");
        }

        return text.ToString().TrimEnd();
    }

    public override void _Ready()
    {
        if (Match is { } match)
        {
            match.GatherHandler = Follow;
            match.GatherArea = at => Covers(at.X) || LevelTrial.Covers(at.X);
        }

        Callable.From(Resume).CallDeferred();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: PhotoKey } && Place.DebugCommandsEnabled)
        {
            GetViewport().SetInputAsHandled();
            TakePhoto();
        }
        else if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: CampKey or DungeonKey } key && CanShow)
        {
            GetViewport().SetInputAsHandled();
            Go(key.PhysicalKeycode == DungeonKey);
        }
        else if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: CampKey or DungeonKey } && Place.DebugCommandsEnabled && IsClient)
        {
            GetViewport().SetInputAsHandled();
            Place.LevelNotice.ShowText(Tr(HostDecidesKey));
            GD.Print("[campioni] su un client i luoghi campione li sceglie chi ospita");
        }
    }

    /// <summary>Apre un luogo campione e ci porta il personaggio, se i comandi di prova sono accesi; in gruppo, anche tutti gli altri.</summary>
    public void Go(bool dungeon) => Open(() =>
    {
        Show(dungeon);
        Place.Player.GlobalPosition = Shown!.GetNode<Node3D>("Start").GlobalPosition;
        Place.Camera.SetLook(0f, Mathf.DegToRad(-8f));
        Match?.Gather(Level!.Name, Place.Player.GlobalPosition);
    });

    private MatchSync? Match => Place.GetNodeOrNull<MatchSync>("Match");

    private bool IsClient => Match is { IsClient: true };

    // Su un client il posto del personaggio lo controlla l'ospite, che lo riporterebbe indietro: i luoghi li sceglie lui, per tutti.
    private bool CanShow => Place.DebugCommandsEnabled && !IsClient;

    // Sul client: l'ospite porta il gruppo in un luogo campione. Lo si costruisce sotto «Caricamento…», se non c'è già, e poi ci si va.
    private void Follow(string level, Action arrive)
    {
        // Un altro luogo da provare, dal comando «vai» della console di prova (SNZ-213): lo costruisce LevelTrial.
        if (level is not (CampLevel or DungeonLevel) && Place.GetNodeOrNull<LevelTrial>("LevelTrial") is { } trial && trial.Follow(level, arrive))
        {
            return;
        }

        if (level is not (CampLevel or DungeonLevel))
        {
            GD.PushWarning($"[campioni] l'ospite porta il gruppo in un luogo che non è un campione: {level}");
            arrive();
            return;
        }

        void Enter()
        {
            if (Level?.Name != level || Shown is null)
            {
                Show(level == DungeonLevel);
            }

            arrive();
            Place.Camera.SetLook(0f, Mathf.DegToRad(-8f));
        }

        if (Place.UnderLoading is { } underLoading)
        {
            underLoading(Enter);
        }
        else
        {
            Enter();
        }
    }

    // Sotto «Caricamento…», che è della scena principale: se il luogo non si costruisce, riporta lei al menu.
    private void Open(Action open)
    {
        if (!CanShow)
        {
            return;
        }

        if (Place.UnderLoading is { } underLoading)
        {
            underLoading(open);
        }
        else
        {
            open();
        }
    }

    // Senza finestra non c'è un'immagine: resta il resoconto.
    private async void TakePhoto()
    {
        var name = Path.Combine(SaveLocation.ResolveRoot(), $"foto-{DateTime.Now:yyyyMMdd-HHmmss}");
        var report = Report();
        GD.Print(report);
        try
        {
            Directory.CreateDirectory(SaveLocation.ResolveRoot());
            File.WriteAllText($"{name}.txt", report + System.Environment.NewLine);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushError($"[campioni] la foto non si salva: {error.Message}");
            return;
        }

        if (DisplayServer.GetName() == "headless")
        {
            return;
        }

        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (IsInsideTree())
        {
            using var image = GetViewport().GetTexture().GetImage();
            var result = image.SavePng($"{name}.png");
            GD.Print($"[campioni] foto {name}.png: {result}");
        }
    }

    // La scena principale mette il personaggio dov'era nello stesso fotogramma in cui apre la scena di prova.
    private void Resume()
    {
        if (IsInsideTree() && Covers(Place.Player.GlobalPosition.X))
        {
            Open(() =>
            {
                Show(Place.Player.GlobalPosition.X > (CampX + DungeonX) / 2f);
                Match?.Gather(Level!.Name, Shown!.GetNode<Node3D>("Start").GlobalPosition);
            });
        }
    }

    private void Show(bool dungeon)
    {
        var levels = Place.Levels ?? throw new InvalidOperationException("La scena di prova non ha i luoghi.");
        var plan = levels.PlanOf(dungeon ? DungeonLevel : CampLevel);
        if (!ResourceLoader.Exists(LevelPlace.SurroundingsScene(plan.Level.Surroundings)))
        {
            throw new InvalidOperationException($"{plan.Level.File}: l'ambiente {plan.Level.Surroundings} non c'è.");
        }

        // Ciò che può mancare si guarda prima di costruire, e ciò che è nato a metà si libera.
        var (x, y, z) = plan.Start ?? throw new InvalidOperationException($"{plan.Level.File}: manca il marcatore inizio.");
        var square = dungeon ? null : levels.PlanOf(SquareLevel);
        var shown = new Node3D { Name = dungeon ? "SampleDungeon" : "SampleCamp" };
        LevelPlace level;
        try
        {
            shown.AddChild(level = LevelPlace.Build(plan));
            if (square is not null)
            {
                var beside = LevelPlace.Build(square);
                beside.Position = SquareCorner;
                shown.AddChild(beside);
                InviteToWork(square, beside, shown);
            }
        }
        catch
        {
            shown.Free();
            throw;
        }

        level.Position = dungeon ? DungeonCorner : CampCorner;
        shown.Position = new Vector3(dungeon ? DungeonX : CampX, 0f, 0f);
        LevelTrial.Invite(Place, plan, level, shown);
        shown.AddChild(new Marker3D { Name = "Start", Position = level.Position + new Vector3(x, y, z) });

        if (Shown is { } before)
        {
            Place.RemoveChild(before);
            before.QueueFree();
        }

        (Shown, Level) = (shown, level);
        Place.AddChild(shown);
        foreach (var place in shown.GetChildren().OfType<LevelPlace>())
        {
            Place.Dummies?.Enter(place, $"{shown.Name}/{place.Name}", place.Plan.Level.Name);
        }

        UseSurroundings(plan.Level.Surroundings);
    }

    // SNZ-27: nella piazza, finché le strutture non si costruiscono sui lotti (SNZ-26), si lavora all'incudine della Fucina. Solo le
    // strutture: i mercanti delle botteghe restano della città.
    private void InviteToWork(LevelPlan plan, LevelPlace level, Node3D shown)
    {
        if (Place.Interactions is not { } interactions)
        {
            return;
        }

        var invite = GameScenes.Instantiate<InteractionInvite>(InteractionInvite.Scene);
        invite.Spots = interactions.Place(plan, level, kind => kind == LevelMarkerKind.Structure);
        (invite.Player, invite.Camera, invite.Reach) = (Place.Player, Place.Camera, interactions.Reach);
        invite.CanAct = () => Place.GetNodeOrNull<PointerControl>(LevelTrial.PointerControlPath) is not { IsScreenOpen: true } && !Place.PlayerCombat.IsDead && !Place.PlayerCombat.IsDown && Place.OffersRescue?.Invoke() != true;
        shown.AddChild(invite);
    }

    // Un luogo ha un ambiente e un sole soli: i suoi prendono il posto di quelli della scena di prova.
    private void UseSurroundings(string name)
    {
        var surroundings = GameScenes.Instantiate<Node3D>(LevelPlace.SurroundingsScene(name));
        Place.GetNode<WorldEnvironment>("WorldEnvironment").Environment = surroundings.GetNode<WorldEnvironment>("WorldEnvironment").Environment;
        var sun = Place.GetNode<DirectionalLight3D>("Sun");
        var own = surroundings.GetNodeOrNull<DirectionalLight3D>("Sun");
        sun.Visible = own is not null;
        if (own is not null)
        {
            (sun.Basis, sun.LightColor, sun.LightEnergy) = (own.Basis, own.LightColor, own.LightEnergy);
        }

        surroundings.Free();
        Place.GetNode<DayLight>("DayLight").TakePlace();
        Place.GetNode<LocationGraphics>("Graphics").Apply();
    }
}
