using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Godot;
using Sanzen.Boot;
using Sanzen.Net;

namespace Sanzen.World;

/// <summary>
/// I due luoghi campione di SNZ-6, per giudicare lo stile dei pezzi d'ambiente: un comando di prova della scena di prova,
/// che si toglie quando i luoghi veri ci sono. <see cref="CampKey"/> porta il personaggio nell'angolo del campo base,
/// <see cref="DungeonKey"/> nella stanza del dungeon; stanno lontano dalla scena di prova, oltre ciò che la camera
/// disegna, e ognuno ha la sua luce. Chi riprende la partita da uno dei due lo ritrova. <see cref="PhotoKey"/> salva
/// nella cartella dei salvataggi ciò che si vede e un resoconto, per mandarli a chi sviluppa.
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

    public const string CampScene = "res://scenes/world/sample_camp.tscn";
    public const string DungeonScene = "res://scenes/world/sample_dungeon.tscn";

    // Le superfici che fanno luce e si muovono.
    private static readonly string[] MovingLights = ["amb_torcia_emissivo", "amb_torcia_palo_emissivo", "amb_fuoco_emissivo", "amb_portale_emissivo"];

    private const float CampX = 200f;
    private const float DungeonX = 400f;

    private TestPlay Place => GetParent<TestPlay>();

    /// <summary>Il luogo campione in cui si è, se si è in uno.</summary>
    public Node3D? Shown { get; private set; }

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
            var fields = samples.Show(dungeon) ? samples.Fields() : [];
            GD.Print(samples.Report());
            missing += fields.Count == 0 ? 1 : fields.Count(field => field.Missing() is not null);
            missing += samples.StillParts().Count;
        }

        GD.Print(missing == 0 ? "[campioni] completi" : $"[campioni] incompleti: {missing}");
        tree.Quit(missing == 0 ? 0 : 1);
    }

    /// <summary>I gruppi di copie del luogo aperto.</summary>
    public List<PieceField> Fields() => Shown?.GetChildren().OfType<PieceField>().ToList() ?? [];

    /// <summary>
    /// Le chiome, le fiamme e le particelle del luogo aperto a cui manca ciò che le muove o le colora. Le chiome e le
    /// fiamme si riconoscono dal nome della superficie, che è quello della texture; le altre luci dipinte (vetri, bocce,
    /// cristalli) stanno ferme.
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
        foreach (var field in Fields())
        {
            text.AppendLine($"[campioni] {field.Name}: {field.Places.Length} posti, {field.Multimesh?.InstanceCount} copie, visibili {field.Multimesh?.VisibleInstanceCount}, riquadro {field.GetAabb()}: {field.Missing() ?? "a posto"}");
        }

        var particles = Particles().Where(one => one.IsVisibleInTree()).ToList();
        text.AppendLine($"[campioni] si muovono {MovingSurfaces().Count} chiome e fiamme, {particles.Sum(one => (int)(one.Amount * one.AmountRatio))} particelle in {particles.Count} gruppi");
        foreach (var still in StillParts())
        {
            text.AppendLine($"[campioni] {still}");
        }

        return text.ToString().TrimEnd();
    }

    public override void _Ready() => Callable.From(Resume).CallDeferred();

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: PhotoKey } && Place.DebugCommandsEnabled)
        {
            GetViewport().SetInputAsHandled();
            TakePhoto();
        }
        else if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: CampKey or DungeonKey } key && Show(key.PhysicalKeycode == DungeonKey))
        {
            Place.Player.GlobalPosition = Shown!.GetNode<Node3D>("Start").GlobalPosition;
            Place.GetNode<ThirdPersonCamera>("ThirdPersonCamera").SetLook(0f, Mathf.DegToRad(-8f));
            GetViewport().SetInputAsHandled();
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
        if (IsInsideTree() && Place.Player.GlobalPosition.X > (CampX / 2f))
        {
            Show(Place.Player.GlobalPosition.X > (CampX + DungeonX) / 2f);
        }
    }

    private bool Show(bool dungeon)
    {
        // Su un client il posto del personaggio lo controlla l'ospite, che lo riporterebbe indietro.
        if (!Place.DebugCommandsEnabled || Place.GetNodeOrNull<MatchSync>("Match") is { IsClient: true })
        {
            return false;
        }

        if (Shown is { } before)
        {
            Place.RemoveChild(before);
            before.QueueFree();
        }

        Shown = GameScenes.Instantiate<Node3D>(dungeon ? DungeonScene : CampScene);
        Shown.Position = new Vector3(dungeon ? DungeonX : CampX, 0f, 0f);

        // Un luogo ha un ambiente e un sole soli: quelli del campione prendono il posto dei valori della scena di prova.
        var light = Shown.GetNode<WorldEnvironment>("WorldEnvironment");
        Place.GetNode<WorldEnvironment>("WorldEnvironment").Environment = light.Environment;
        Shown.RemoveChild(light);
        light.QueueFree();
        var sun = Place.GetNode<DirectionalLight3D>("Sun");
        sun.Visible = !dungeon;
        if (Shown.GetNodeOrNull<DirectionalLight3D>("Sun") is { } own)
        {
            (sun.Basis, sun.LightColor, sun.LightEnergy) = (own.Basis, own.LightColor, own.LightEnergy);
            Shown.RemoveChild(own);
            own.QueueFree();
        }

        Place.AddChild(Shown);
        Place.GetNode<LocationGraphics>("Graphics").Apply();
        return true;
    }
}
