using System;
using System.Linq;
using Godot;
using Sanzen.Boot;

namespace Sanzen.World;

/// <summary>
/// Prepara un luogo appena aperto (SNZ-105). La prima volta che disegna qualcosa in un modo nuovo il motore ne compila le
/// pipeline, e il gioco si ferma: qui succede sotto la schermata di caricamento. Nei primi fotogrammi mette davanti alla
/// camera ciò che nel luogo si vedrà solo dopo: un corpo vestito che sfuma, uno col lampo del colpo, uno col velo della schivata, una pila a terra. Sono copie,
/// e poi spariscono: il corpo del giocatore non si tocca, la sua dissolvenza resta solo della camera.
/// <para>Le pipeline dipendono anche dall'antialiasing: cambiandolo nelle Opzioni in partita si compilano lì.</para>
/// </summary>
public partial class ScenePreparation : Node
{
    public const string NodeName = "ScenePreparation";

    private const string BodyScene = "res://scenes/visual/base_body.tscn";
    private const string GroundItemScene = "res://scenes/gameplay/ground_item.tscn";

    // Gli shader e le particelle dei luoghi (SNZ-6): uno per tipo, l'elenco è in ELENCO.md. Chi ne aggiunge uno lo mette qui.
    private static readonly string[] MovingScenes = ["res://scenes/visual/amb_albero_arancio.tscn", "res://scenes/visual/amb_torcia.tscn", "res://scenes/visual/amb_portale.tscn", "res://asset/modelli/amb_manichino_allenamento.bbmodel"];

    // Gli stessi materiali nei blocchi di copie dei luoghi (SNZ-108), che il motore disegna a modo suo.
    private static readonly string[] MovingBlocks = ["res://scenes/visual/amb_erba_alta.tscn", "res://scenes/visual/amb_foglia.tscn", "res://scenes/visual/amb_albero_arancio.tscn", "res://scenes/visual/amb_finestra_vetro.tscn", "res://scenes/visual/amb_serra_volta_vetro.tscn"];

    // Gli effetti di chi corre (SNZ-111) e di chi colpisce con la spada, e la paglia del manichino (SNZ-134): compaiono la prima volta che lo si fa.
    private static readonly string[] Swarms = ["res://scenes/visual/foot_dust.tscn", "res://scenes/visual/wind_trails.tscn", "res://scenes/visual/dash_wind.tscn", "res://scenes/visual/sword_trail.tscn", "res://scenes/visual/sword_shards.tscn", "res://scenes/visual/straw_bits.tscn"];

    // Il primo disegno è quello lungo; gli altri sono di margine, perché la camera si sposta sul personaggio.
    private const int Frames = 4;

    private Node3D? _samples;
    private int _frames;

    /// <summary>La camera del luogo: le copie le stanno davanti.</summary>
    public required Camera3D Camera { get; init; }

    /// <summary>Il materiale del lampo di chi è colpito.</summary>
    public Material? FlashMaterial { get; init; }

    /// <summary>E il velo di chi ha schivato (SNZ-113).</summary>
    public Material? DodgeMaterial { get; init; }

    /// <summary>Chi veste le copie del corpo (SNZ-121); senza, restano nude.</summary>
    public Gameplay.Wardrobe? Wardrobe { get; init; }

    /// <summary>Se fra i comandi di prova c'è il Re dei Lumi (SNZ-5), che compare mentre si gioca.</summary>
    public bool WithBoss { get; init; }

    /// <summary>Il luogo è pronto, o si è chiuso prima. Si chiama una volta.</summary>
    public required Action Finished { get; init; }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _samples = new Node3D { Name = "Samples", Position = new Vector3(0f, -1f, -3f) };
        var faded = Sample<Gameplay.ModularRig>(BodyScene, -0.8f);
        Wardrobe?.Dress(faded, null);
        BodyFade.Show(faded, 0.5f);
        var hit = Sample<Gameplay.ModularRig>(BodyScene, 0f);
        Wardrobe?.Dress(hit, null);
        hit.GetNode<GeometryInstance3D>("Model/Skeleton3D/Mesh").MaterialOverlay = FlashMaterial;
        var dodged = Sample<Gameplay.ModularRig>(BodyScene, -0.4f);
        Wardrobe?.Dress(dodged, null);
        Gameplay.HitFlash.Veil(dodged.GetNode<GeometryInstance3D>("Model/Skeleton3D/Mesh"), DodgeMaterial);

        // I pezzi di ogni classe (SNZ-5), che compaiono con chi entra: pieni col velo, e mentre sfumano.
        foreach (var characterClass in Wardrobe?.Outfits.Classes ?? [])
        {
            foreach (var isFading in new[] { false, true })
            {
                var dressed = Sample<Gameplay.ModularRig>(BodyScene, 0.4f);
                Wardrobe!.Dress(dressed, null);
                Wardrobe.Outfits.Wear(dressed, characterClass.Value);
                if (isFading)
                {
                    BodyFade.Show(dressed, 0.5f);
                }
                else
                {
                    Gameplay.HitFlash.Veil(dressed.GetNode<GeometryInstance3D>("Model/Skeleton3D/Mesh"), DodgeMaterial);
                }
            }
        }

        var ground = Sample<Gameplay.GroundItem>(GroundItemScene, 0.8f);
        foreach (var scene in MovingScenes)
        {
            Sample<Node3D>(scene, 0f);
        }

        if (WithBoss)
        {
            Sample<Gameplay.ModularRig>(BossPreview.FigureScene, 0f);
        }

        foreach (var look in MovingBlocks.Select(PieceLook.OfScene))
        {
            var copies = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = look.Mesh, InstanceCount = 1 };
            copies.SetInstanceTransform(0, Transform3D.Identity);
            _samples.AddChild(new MultiMeshInstance3D { Multimesh = copies, MaterialOverride = look.MaterialOverride });
        }

        Camera.AddChild(_samples);
        foreach (var swarm in Swarms)
        {
            Sample<CubeSwarm>(swarm, 0.4f).ShowSample();
        }

        // E le schegge di ciò che si rompe (SNZ-244), coi colori di ogni copia.
        Sample<Gameplay.Gathering.ShatterBursts>(Gameplay.Gathering.ShatterBursts.Scene, 0.4f).ShowSample();

        // E gli effetti delle abilità e dei loro stati (SNZ-374): le fiammelle, il ghiaccio e i suoi pezzi.
        Sample<AbilityLooks>(AbilityLooks.Scene, -0.4f).ShowSample();

        ground.Label.Text = "1"; // senza testo non si disegna
        ground.NameShown = true; // e nascosta non si prepara
    }

    public override void _Process(double delta)
    {
        if (++_frames > Frames)
        {
            // Ciò che il caricamento ha lasciato, adesso: più tardi sarebbe uno scatto mentre si gioca.
            GC.Collect();
            QueueFree();
            SetProcess(false);
        }
    }

    public override void _ExitTree()
    {
        // Se è la scena a chiudersi, le copie se ne vanno con la camera.
        if (_samples is not null && IsInstanceValid(_samples))
        {
            _samples.QueueFree();
        }

        Finished();
    }

    private T Sample<T>(string scene, float x)
        where T : Node3D
    {
        var sample = GameScenes.Instantiate<T>(scene);
        sample.Position = new Vector3(x, 0f, 0f);
        _samples!.AddChild(sample);
        return sample;
    }
}
