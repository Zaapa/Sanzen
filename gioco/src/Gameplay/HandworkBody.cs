using System;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Models;
using Sanzen.Core.Rules.Crafting;

namespace Sanzen.Gameplay;

/// <summary>
/// Gli attrezzi e gli effetti del lavoro a mano sul corpo di un personaggio (SNZ-276, i modelli di SNZ-277), per sé in prima persona e per gli
/// altri da fuori: il martello nella destra e la pinza nella sinistra (due <see cref="BoneAttachment3D"/>, come la spada), il pezzo fra le ganasce
/// nel suo stadio (<see cref="HandworkPiece"/>, i modelli <c>mod_pezzo_&lt;nome&gt;_&lt;stadio&gt;</c>), il crogiolo e il getto della colata, le
/// scintille della martellata e il vapore della tempra. Che cosa si vede dipende dalla posa (<see cref="Show"/>): nel mantice e alla mola niente
/// martello, nell'incordatura l'arco in mano. Le misure, i modelli e il nome del pezzo di ogni prodotto stanno in <c>handwork_body.tscn</c>.
/// <para>SNZ-284, il Laboratorio (i modelli di SNZ-285): il pestello nella destra al mortaio; al calderone il mestolo nella destra e il
/// soffietto nella sinistra, che dalla SNZ-377 non si vede (il fuoco si tiene da sé); all'alambicco la boccetta nella destra, vuota, mezza o piena (<see cref="Bottle"/>), che si
/// tappa (<see cref="Cork"/>).</para>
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
    private static readonly StringName CorkClip = "cork";

    // Le clip degli attrezzi, una per gesto, col nome del gesto in minuscolo (SNZ-377).
    private static readonly StringName[] ToolClips = [.. Enum.GetNames<HandworkGesture>().Select(name => new StringName(name.ToLowerInvariant()))];

    private readonly Node3D?[] _pieces = new Node3D?[4];
    private Node3D _hammer = null!;
    private Node3D _tongs = null!;
    private Node3D _crucible = null!;
    private Node3D _stream = null!;
    private Node3D _mould = null!;
    private Node3D _mouldMetal = null!;
    private Node3D _mouldArrow = null!;
    private Node3D _sparks = null!;
    private Node3D _steam = null!;
    private Node3D _string = null!;
    private Node3D _pestle = null!;
    private Node3D _ladle = null!;
    private Node3D _bellows = null!;
    private readonly Node3D[] _bottles = new Node3D[3];
    private int _bottle;
    private Node3D? _held;
    private float _stringLength;
    private bool _isStringing;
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

    /// <summary>Il nome del pezzo di ogni prodotto (l'oggetto della ricetta), nei nomi dei modelli: <c>forged_sword</c> → <c>spada</c>.</summary>
    [Export]
    public Godot.Collections.Dictionary<string, string> Pieces { get; set; } = [];

    /// <summary>Il percorso dei modelli del pezzo, col nome del pezzo ({0}) e lo stadio ({1}).</summary>
    [Export]
    public string PiecePath { get; set; } = string.Empty;

    /// <summary>Gli stadi nei nomi dei modelli, nell'ordine di <see cref="HandworkPiece"/> dal lingotto al temprato.</summary>
    [Export]
    public string[] Stages { get; set; } = [];

    /// <summary>Dove si lega la corda all'arco, nella misura del pezzo (il ricciolo di sotto, SNZ-334): da lì va alla mano destra.</summary>
    [Export]
    public Vector3 StringFrom { get; set; }

    /// <summary>Quanto è sottile la corda rispetto al suo modello (come in <c>short_bow.tscn</c>).</summary>
    [Export]
    public float StringWidth { get; set; }

    /// <summary>Per le prove: la corda dell'arco, che nell'incordatura va dal ricciolo alla mano destra.</summary>
    public Node3D BowString => _string;

    /// <summary>Dove arriva il getto della colata, nella misura del getto (dal becco in giù): lì si mette lo stampo (SNZ-377).</summary>
    [Export]
    public Vector3 StreamLanding { get; set; }

    /// <summary>A che altezza dello stampo è la tacca, in parti della sua profondità (SNZ-377).</summary>
    [Export]
    public float MouldMark { get; set; }

    /// <summary>Quanto è fondo lo stampo dentro, in metri: il metallo sale da lì fino all'orlo (SNZ-377).</summary>
    [Export]
    public float MouldDepth { get; set; }

    /// <summary>La freccia sopra lo stampo: x quanto sta sopra l'orlo, y quanto va su e giù, in metri; z quanto dura un su e giù, in secondi.</summary>
    [Export]
    public Vector3 MouldArrow { get; set; }

    /// <summary>In quanti secondi lo stampo raggiunge il punto dove arriva il getto, quando il crogiolo si muove (SNZ-377).</summary>
    [Export]
    public float MouldFollowSeconds { get; set; }

    /// <summary>Per le prove: lo stampo della colata, acceso sotto il becco del crogiolo.</summary>
    public Node3D PourMould => _mould;

    /// <summary>Per le prove: dove arriva il getto adesso.</summary>
    public Vector3 StreamEnd => _stream.GlobalTransform * StreamLanding;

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
        _string = GetNode<Node3D>("String");
        _mould = GetNode<Node3D>("Mould");
        _mouldMetal = _mould.GetNode<Node3D>("Metal");
        _mouldArrow = _mould.GetNode<Node3D>("Arrow");
        _stringLength = _string.GetNodeOrNull<MeshInstance3D>("Mesh")?.GetAabb().Size.Z ?? 0f;
        Clear();
        SetProcess(false);
    }

    public override void _Process(double delta)
    {
        if (_sparks.Visible)
        {
            _sparkLeft -= (float)delta;
            _sparks.Visible = _sparkLeft > 0f;
        }

        if (_isStringing)
        {
            Stretch();
        }

        SetProcess(_sparks.Visible || _isStringing);
    }

    /// <summary>Il pezzo che si lavora: quello del prodotto <paramref name="product"/>, se la scena ne sa il nome; senza, niente pezzo.</summary>
    public void Prepare(ItemId product)
    {
        if (_product == product)
        {
            return;
        }

        _product = product;
        (_held, _isStringing) = (null, false);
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
        _pestle.Visible = pose == HandworkPose.Pestle;
        _ladle.Visible = pose == HandworkPose.Stir;
        _bellows.Visible = false; // SNZ-377: il fuoco del calderone si tiene da sé, il soffietto non serve più
        _bottle = pose == HandworkPose.Cork ? 2 : 0;
        for (var fill = 0; fill < _bottles.Length; fill++)
        {
            _bottles[fill].Visible = pose is HandworkPose.Distill or HandworkPose.Cork && fill == _bottle;
        }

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

        // L'arco si incorda in mano, senza la pinza; la corda va dal ricciolo di sotto alla mano destra, e si tende con lei.
        _held = shown >= 0 ? _pieces[shown] : null;
        if (_pieceSocket is not null && _leftHand is not null && _held is { } held)
        {
            var parent = pose == HandworkPose.String ? _leftHand : _pieceSocket;
            if (held.GetParent() != parent)
            {
                held.Reparent(parent, false);
            }
        }

        _isStringing = pose == HandworkPose.String && _held is not null && _stringLength > 0f;
        _string.Visible = _isStringing;
        if (_isStringing)
        {
            Stretch();
            SetProcess(true);
        }
    }

    /// <summary>La boccetta in mano all'alambicco: 0 vuota, 1 mezza (si riempie), 2 piena e tappata.</summary>
    public void Bottle(int fill)
    {
        var shown = Math.Clamp(fill, 0, _bottles.Length - 1);
        if (shown == _bottle || !(_bottles[0].Visible || _bottles[1].Visible || _bottles[2].Visible))
        {
            return;
        }

        _bottle = shown;
        for (var each = 0; each < _bottles.Length; each++)
        {
            _bottles[each].Visible = each == shown;
        }
    }

    /// <summary>Il colore della pozione nella boccetta mezza e piena, <c>#rrggbb</c>: i toni «tinta» del liquido (<see cref="BrewTint"/>).</summary>
    public void Liquid(string color)
    {
        var tint = ModelTint.Read(color, BrewTint.Of(color)).Value;
        HandworkTools.Tint(_bottles[1], tint);
        HandworkTools.Tint(_bottles[2], tint);
    }

    /// <summary>
    /// Il punto in cui si attaccano le clip degli attrezzi in mano (SNZ-377, per i modelli di SNZ-378): a ogni gesto, ogni attrezzo in mano che
    /// ha un <c>AnimationPlayer</c> figlio con una clip col nome del gesto in minuscolo (<c>beat</c> per il pestello, <c>strike</c> per il
    /// martello, <c>bellows</c> per il soffietto, …: i nomi di <see cref="HandworkGesture"/>) la fa ripartire dall'inizio. Senza la clip non
    /// cambia niente. Lo chiama <see cref="HandworkLook.Gesture"/>, per chi lavora e per chi guarda.
    /// </summary>
    public void PlayTool(HandworkGesture gesture)
    {
        var clip = ToolClips[(int)gesture];
        foreach (var tool in (ReadOnlySpan<Node3D>)[_hammer, _tongs, _pestle, _ladle, _bellows, _bottles[0], _bottles[1], _bottles[2]])
        {
            if (tool is not null && tool.Visible && tool.GetNodeOrNull<AnimationPlayer>("AnimationPlayer") is { } player && player.HasAnimation(clip))
            {
                player.Stop();
                player.Play(clip);
            }
        }
    }

    /// <summary>La boccetta piena si tappa.</summary>
    public void Cork()
    {
        Bottle(2);
        if (_bottles[2].GetNodeOrNull<AnimationPlayer>("AnimationPlayer") is { } player)
        {
            player.Stop();
            player.Play(CorkClip);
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

    /// <summary>
    /// Lo stampo della colata (SNZ-377: «dove verso?»), acceso proprio dove arriva il getto del crogiolo, con la freccia sopra e la tacca;
    /// <paramref name="fill"/> è il metallo dentro, 1 alla tacca. Con <paramref name="shown"/> falso non si vede.
    /// </summary>
    public void Mould(bool shown, float fill)
    {
        var wasShown = _mould.Visible;
        _mould.Visible = shown && Visible;
        if (!_mould.Visible)
        {
            return;
        }

        // Segue il becco morbido, senza tremare col crogiolo che si inclina.
        var share = wasShown && MouldFollowSeconds > 0f ? 1f - Mathf.Exp(-(float)GetProcessDeltaTime() / MouldFollowSeconds) : 1f;
        _mould.GlobalPosition = _mould.GlobalPosition.Lerp(StreamEnd, share);
        var level = Mathf.Clamp(fill * MouldMark, 0.01f, 1f);
        _mouldMetal.Scale = new Vector3(1f, level, 1f);
        _mouldMetal.Position = new Vector3(0f, -MouldDepth * (1f - (level / 2f)), 0f);
        var bob = MouldArrow.Z > 0f ? Mathf.Sin(Mathf.Tau * Time.GetTicksMsec() / 1000f / MouldArrow.Z) : 0f;
        _mouldArrow.Position = new Vector3(0f, MouldArrow.X + (MouldArrow.Y * bob), 0f);
    }

    /// <summary>Niente in mano e niente effetti.</summary>
    public void Clear()
    {
        Visible = false;
        _mould.Visible = false;
        _sparks.Visible = false;
        _steam.Visible = false;
        _string.Visible = false;
        _isStringing = false;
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

        _pestle = Move(GetNode<Node3D>("Pestle"), right);
        _ladle = Move(GetNode<Node3D>("Ladle"), right);
        _bellows = Move(GetNode<Node3D>("Bellows"), left);
        _bottles[0] = Move(GetNode<Node3D>("BottleEmpty"), right);
        _bottles[1] = Move(GetNode<Node3D>("BottleHalf"), right);
        _bottles[2] = Move(GetNode<Node3D>("BottleFull"), right);
        foreach (var tool in new[] { _hammer, _tongs, _crucible, _stream, _pestle, _ladle, _bellows, _bottles[0], _bottles[1], _bottles[2] })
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

    // La corda tesa dal ricciolo dell'arco alla presa della mano destra (dove starebbe il martello): solo trasformazioni, niente si alloca.
    private void Stretch()
    {
        if (_held is null)
        {
            return;
        }

        var from = _held.GlobalTransform * StringFrom;
        var to = _hammer.GlobalPosition;
        var way = to - from;
        var length = way.Length();
        if (length < 0.001f)
        {
            return;
        }

        var along = way / length;
        var side = along.Cross(Mathf.Abs(along.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized();
        var up = along.Cross(side);
        _string.GlobalTransform = new Transform3D(new Basis(side * StringWidth, up * StringWidth, along * (length / _stringLength)), (from + to) / 2f);
    }

    private static Node3D Move(Node3D node, Node3D to)
    {
        node.GetParent().RemoveChild(node);
        to.AddChild(node);
        return node;
    }
}
