using System;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Crafting;

namespace Sanzen.Gameplay;

/// <summary>
/// Gli attrezzi e gli effetti del lavoro a mano sul corpo di un personaggio (SNZ-276, i modelli di SNZ-277), per sé in prima persona e per gli
/// altri da fuori: il martello nella destra e la pinza nella sinistra (due <see cref="BoneAttachment3D"/>, come la spada), il pezzo fra le ganasce
/// nel suo stadio (<see cref="HandworkPiece"/>, i modelli <c>mod_pezzo_&lt;nome&gt;_&lt;stadio&gt;</c>), il crogiolo e il getto della colata, le
/// scintille della martellata e il vapore della tempra. Che cosa si vede dipende dalla posa (<see cref="Show"/>): nel mantice e alla mola niente
/// martello, nell'incordatura l'arco in mano. Le misure, i modelli e il nome del pezzo di ogni prodotto stanno in <c>handwork_body.tscn</c>.
/// </summary>
public partial class HandworkBody : Node3D
{
    /// <summary>La scena.</summary>
    public const string Scene = "res://scenes/gameplay/handwork_body.tscn";

    /// <summary>Il nome del nodo sullo scheletro.</summary>
    public const string NodeName = "HandworkBody";

    private static readonly StringName BurstClip = "burst";
    private static readonly StringName SmallBurstClip = "burst_small";
    private static readonly StringName StreamClip = "stream";
    private static readonly StringName SteamClip = "steam";

    private readonly Node3D?[] _pieces = new Node3D?[4];
    private Node3D _hammer = null!;
    private Node3D _tongs = null!;
    private Node3D _crucible = null!;
    private Node3D _stream = null!;
    private Node3D _sparks = null!;
    private Node3D _steam = null!;
    private Node3D? _pieceSocket;
    private Node3D? _leftHand;
    private Node3D? _face;
    private AnimationPlayer? _sparkPlayer;
    private AnimationPlayer? _steamPlayer;
    private float _sparkLeft;
    private ItemId? _product;

    /// <summary>L'osso della mano destra, col martello.</summary>
    [Export]
    public string RightBone { get; set; } = string.Empty;

    /// <summary>L'osso della mano sinistra, con la pinza.</summary>
    [Export]
    public string LeftBone { get; set; } = string.Empty;

    /// <summary>Il marcatore della pinza dove sta il pezzo.</summary>
    [Export]
    public string PieceSocket { get; set; } = string.Empty;

    /// <summary>Il marcatore del crogiolo dove esce il getto.</summary>
    [Export]
    public string SpoutSocket { get; set; } = string.Empty;

    /// <summary>Il marcatore del martello dove batte.</summary>
    [Export]
    public string FaceSocket { get; set; } = string.Empty;

    /// <summary>Il nome del pezzo di ogni prodotto (l'oggetto della ricetta), nei nomi dei modelli: <c>iron_sword</c> → <c>spada</c>.</summary>
    [Export]
    public Godot.Collections.Dictionary<string, string> Pieces { get; set; } = [];

    /// <summary>Il percorso dei modelli del pezzo, col nome del pezzo ({0}) e lo stadio ({1}).</summary>
    [Export]
    public string PiecePath { get; set; } = string.Empty;

    /// <summary>Gli stadi nei nomi dei modelli, nell'ordine di <see cref="HandworkPiece"/> dal lingotto al temprato.</summary>
    [Export]
    public string[] Stages { get; set; } = [];

    /// <summary>Quanto si vedono le scintille di un colpo, in secondi: poi si nascondono.</summary>
    [Export]
    public float SparkSeconds { get; set; }

    /// <summary>Gli attrezzi e gli effetti del lavoro sul corpo <paramref name="body"/> (la scena col modello in <c>Model/Skeleton3D</c>), nascosti; se ci sono già, quelli.</summary>
    public static HandworkBody Attach(Node3D body)
    {
        ArgumentNullException.ThrowIfNull(body);
        var skeleton = body.GetNode<Skeleton3D>("Model/Skeleton3D");
        if (skeleton.GetNodeOrNull<HandworkBody>(NodeName) is { } already)
        {
            return already;
        }

        var look = GameScenes.Instantiate<HandworkBody>(Scene);
        look.Name = NodeName;
        skeleton.AddChild(look);
        look.Mount(skeleton);
        return look;
    }

    public override void _Ready()
    {
        _sparks = GetNode<Node3D>("Sparks");
        _steam = GetNode<Node3D>("Steam");
        _sparkPlayer = _sparks.GetNodeOrNull<AnimationPlayer>("AnimationPlayer");
        _steamPlayer = _steam.GetNodeOrNull<AnimationPlayer>("AnimationPlayer");
        Clear();
        SetProcess(false);
    }

    public override void _Process(double delta)
    {
        _sparkLeft -= (float)delta;
        if (_sparkLeft <= 0f)
        {
            _sparks.Visible = false;
            SetProcess(false);
        }
    }

    /// <summary>Il pezzo che si lavora: quello del prodotto <paramref name="product"/>, se la scena ne sa il nome; senza, niente pezzo.</summary>
    public void Prepare(ItemId product)
    {
        if (_product == product)
        {
            return;
        }

        _product = product;
        for (var stage = 0; stage < _pieces.Length; stage++)
        {
            _pieces[stage]?.QueueFree();
            _pieces[stage] = null;
        }

        if (!Pieces.TryGetValue(product.Value, out var name) || _pieceSocket is null)
        {
            return;
        }

        for (var stage = 0; stage < _pieces.Length && stage < Stages.Length; stage++)
        {
            var scene = GD.Load<PackedScene>(string.Format(System.Globalization.CultureInfo.InvariantCulture, PiecePath, name, Stages[stage]));
            var piece = scene.Instantiate<Node3D>();
            piece.Visible = false;
            _pieceSocket.AddChild(piece);
            _pieces[stage] = piece;
        }
    }

    /// <summary>
    /// Che cosa c'è in mano nella posa <paramref name="pose"/>, col pezzo allo stadio <paramref name="piece"/>; <paramref name="pouring"/> mostra il
    /// getto della colata.
    /// </summary>
    public void Show(HandworkPose pose, HandworkPiece piece, bool pouring)
    {
        Visible = true;
        _hammer.Visible = pose is HandworkPose.Hammer or HandworkPose.Rivet or HandworkPose.Quench;
        _tongs.Visible = pose is HandworkPose.Pour or HandworkPose.Hammer or HandworkPose.Rivet or HandworkPose.Quench or HandworkPose.Grind;
        _crucible.Visible = pose == HandworkPose.Pour;
        _stream.Visible = pose == HandworkPose.Pour && pouring;
        var shown = pose is HandworkPose.Bellows or HandworkPose.Pour ? -1 : (int)piece - 1;
        for (var stage = 0; stage < _pieces.Length; stage++)
        {
            if (_pieces[stage] is { } model)
            {
                model.Visible = stage == shown;
            }
        }

        // L'arco si incorda in mano, senza la pinza.
        if (_pieceSocket is not null && _leftHand is not null && shown >= 0 && _pieces[shown] is { } held)
        {
            var parent = pose == HandworkPose.String ? _leftHand : _pieceSocket;
            if (held.GetParent() != parent)
            {
                held.Reparent(parent, false);
            }
        }
    }

    /// <summary>Le scintille di un colpo (grandi per il perfetto, piccole per il buono, niente per il fuori), o il getto della mola.</summary>
    public void Spark(HandworkHit hit, bool grinding)
    {
        if (_sparkPlayer is null || (hit == HandworkHit.Miss && !grinding))
        {
            return;
        }

        _sparks.GlobalPosition = (_face is { } face && _hammer.Visible ? face : _pieceSocket ?? this).GlobalPosition;
        _sparks.Visible = true;
        _sparkPlayer.Stop();
        _sparkPlayer.Play(grinding ? StreamClip : hit == HandworkHit.Perfect ? BurstClip : SmallBurstClip);
        _sparkLeft = SparkSeconds;
        SetProcess(true);
    }

    /// <summary>Il vapore della tempra, sul pezzo nell'acqua: acceso o spento.</summary>
    public void Steam(bool on)
    {
        if (_steamPlayer is null || on == _steam.Visible)
        {
            return;
        }

        _steam.Visible = on;
        if (on)
        {
            _steam.GlobalPosition = (_pieceSocket ?? this).GlobalPosition;
            _steamPlayer.Play(SteamClip);
        }
        else
        {
            _steamPlayer.Stop();
        }
    }

    /// <summary>Niente in mano e niente effetti.</summary>
    public void Clear()
    {
        Visible = false;
        _sparks.Visible = false;
        _steam.Visible = false;
    }

    // Le due mani: la destra col martello, la sinistra con la pinza; il crogiolo e il pezzo fra le ganasce, il getto sotto il becco.
    private void Mount(Skeleton3D skeleton)
    {
        var right = new BoneAttachment3D { Name = "HandworkRight", BoneName = RightBone };
        var left = new BoneAttachment3D { Name = "HandworkLeft", BoneName = LeftBone };
        skeleton.AddChild(right);
        skeleton.AddChild(left);
        _hammer = Move(GetNode<Node3D>("Hammer"), right);
        _tongs = Move(GetNode<Node3D>("Tongs"), left);
        _leftHand = left;
        _pieceSocket = _tongs.FindChild(PieceSocket, true, false) as Node3D;
        _face = _hammer.FindChild(FaceSocket, true, false) as Node3D;
        _crucible = Move(GetNode<Node3D>("Crucible"), _pieceSocket ?? _tongs);
        _stream = Move(GetNode<Node3D>("Stream"), _crucible.FindChild(SpoutSocket, true, false) as Node3D ?? _crucible);
        if (_pieceSocket is null || _face is null)
        {
            GD.PushError($"[lavoro a mano] la pinza non ha {PieceSocket} o il martello non ha {FaceSocket}");
        }

        foreach (var tool in new[] { _hammer, _tongs, _crucible, _stream })
        {
            tool.Visible = false;
        }

        // Le mani seguono il corpo: si nascondono e si mostrano con questo nodo.
        VisibilityChanged += () =>
        {
            right.Visible = Visible;
            left.Visible = Visible;
        };
        right.Visible = false;
        left.Visible = false;
    }

    private static Node3D Move(Node3D node, Node3D to)
    {
        node.GetParent().RemoveChild(node);
        to.AddChild(node);
        return node;
    }
}
