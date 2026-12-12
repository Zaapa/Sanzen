using Godot;
using Sanzen.Boot;
using Sanzen.Net;

namespace Sanzen.World;

/// <summary>
/// I due luoghi campione di SNZ-6, per giudicare lo stile dei pezzi d'ambiente: un comando di prova della scena di prova,
/// che si toglie quando i luoghi veri ci sono. <see cref="CampKey"/> porta il personaggio nell'angolo del campo base,
/// <see cref="DungeonKey"/> nella stanza del dungeon; stanno lontano dalla scena di prova, oltre ciò che la camera
/// disegna, e ognuno ha la sua luce. Chi riprende la partita da uno dei due lo ritrova.
/// </summary>
public partial class StyleSamples : Node
{
    public const Key CampKey = Key.F7;
    public const Key DungeonKey = Key.F8;

    public const string CampScene = "res://scenes/world/sample_camp.tscn";
    public const string DungeonScene = "res://scenes/world/sample_dungeon.tscn";

    private const float CampX = 200f;
    private const float DungeonX = 400f;

    private TestPlay Place => GetParent<TestPlay>();

    /// <summary>Il luogo campione in cui si è, se si è in uno.</summary>
    public Node3D? Shown { get; private set; }

    public override void _Ready() => Callable.From(Resume).CallDeferred();

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: CampKey or DungeonKey } key && Show(key.PhysicalKeycode == DungeonKey))
        {
            Place.Player.GlobalPosition = Shown!.GetNode<Node3D>("Start").GlobalPosition;
            Place.GetNode<ThirdPersonCamera>("ThirdPersonCamera").SetLook(0f, Mathf.DegToRad(-8f));
            GetViewport().SetInputAsHandled();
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
