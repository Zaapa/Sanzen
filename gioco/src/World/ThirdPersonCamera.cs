using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.UI;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.World;

/// <summary>
/// La camera del gioco (T-067, D-53, ARCHITETTURA §7.3, §7.6): in terza persona, sopra una spalla del giocatore
/// locale, legata a lui dalla scena del luogo. La girano il mouse e la levetta destra (le azioni <c>aim_*</c>)
/// finché il puntatore è del gioco (<see cref="PointerControl"/>), con le scelte di <see cref="CameraOptions"/>. Non
/// entra nei muri: una sfera va dalla testa alla camera, e la camera sta al più dove la sfera si ferma. Prima di arrivarci
/// si scosta dal muro e si avvicina, guardando dove il personaggio sta andando (SNZ-107, <see cref="Reach"/>).
/// Da vicino il corpo sfuma (<see cref="BodyFade"/>). Tenendo premuta <c>camera_front_view</c> la
/// stessa camera fa mezzo giro attorno al personaggio (SNZ-91): lo si vede in viso, e oltre lui ciò che ha alle
/// spalle; intanto il corpo non si gira, e si cammina e si colpisce come prima, senza il mirino (SNZ-88).
/// <para>
/// Solo presentazione: velocità, direzione del colpo e danni sono di Sanzen.Core; qui si dice al personaggio dove
/// si guarda (<see cref="LookYaw"/>, <see cref="BodyYaw"/>) e dove si colpisce (<see cref="AimPoint"/>).
/// I valori stanno tutti in <c>scenes/world/third_person_camera.tscn</c>.
/// </para>
/// </summary>
public partial class ThirdPersonCamera : Camera3D
{
    /// <summary>Lo strato <c>corpi</c> di project.godot: ciò che ferma chi cammina.</summary>
    public const uint BodiesLayer = 1;

    /// <summary>Lo strato <c>camera</c> di project.godot: ciò che ferma la camera.</summary>
    public const uint CameraLayer = 2;

    // Quanto il raggio guarda oltre l'arrivo, in metri: di sbieco la sfera tocca un muro ben prima del suo centro.
    private const float RayBeyond = 4f;

    // La spalla resta un po' più lontana dal muro della sfera che cerca dietro: se lo toccasse già, camminando lungo il
    // muro basterebbe un soffio perché quella si fermi subito (SNZ-107).
    private const float SideGap = 0.04f;

    // In quanti posti si prova, da una spalla all'altra, e quanti metri dietro si lasciano pur di scostarsi meno: cercando
    // il posto migliore in assoluto, girando di un grado accanto a un muro la camera salterebbe di lato, e la mira con lei.
    private const int SideSteps = 4;
    private const float SpareMeters = 0.3f;

    // In quanti posti, da dov'era all'altra spalla, si cerca il più vicino quando un muro la ferma (SNZ-116).
    private const int NearestSteps = 24;

    // Al più di quanto resta indietro chi salta o cade, in metri.
    private const float MostBehind = 0.5f;

    // Passando sotto un'architrave: da quanti metri in su è un salto, quanto in fretta finisce la strada che manca,
    // e da quanti metri la finisce tutta. Vale per chi è basso, e per un momento dopo che si è rialzato: ciò da cui è
    // uscito è ancora dietro di lui. Per chi sta in piedi ogni ostacolo ferma la camera subito.
    private const float UnderStart = 0.1f;
    private const float UnderSeconds = 1f;
    private const float UnderEase = 25f;
    private const float UnderEnd = 0.05f;

    // Sotto questa distanza in piano il nemico agganciato è sopra o sotto la testa: la direzione non si sa, e lo sguardo resta.
    private const float LockNearMeters = 0.3f;

    private static readonly StringName SwapShoulderAction = "camera_swap_shoulder";
    private static readonly StringName FrontViewAction = "camera_front_view";
    private static readonly StringName AimLeft = "aim_left";
    private static readonly StringName AimRight = "aim_right";
    private static readonly StringName AimUp = "aim_up";
    private static readonly StringName AimDown = "aim_down";

    // Ciò che del personaggio si vede, col suo posto rispetto a lui.
    private readonly List<(Node3D Node, Transform3D Offset)> _shownParts = [];
    private PlayerController? _player;
    private PointerControl? _pointer;
    private Node3D? _body;
    private Control? _crosshair;

    // Ciò che si chiede alla fisica a ogni fotogramma. Nodi spenti, interrogati a mano: le stesse domande fatte a
    // PhysicsDirectSpaceState3D rispondono con dizionari e liste Godot, che .NET deve finalizzare (SNZ-105).
    private ShapeCast3D _sweep = null!;
    private ShapeCast3D _sweepAside = null!;
    private ShapeCast3D _touch = null!;
    private RayCast3D _wall = null!;

    private (Vector3 Position, float Yaw) _before;
    private (Vector3 Position, float Yaw) _now;
    private CameraShoulder _startShoulder;
    private float _yaw;
    private float _kick;
    private float _kicked;
    private float _pitch;
    private float _side;
    private Arm _arm;
    private float _aimHold;
    private float _transparency;

    // La vista frontale: a che punto è il giro (0 dietro la spalla, 1 davanti), da che parte passa, e quanto il
    // giocatore l'ha girata da sé mentre la tiene. Lo sguardo vero resta quello di prima.
    private float _front;
    private float _frontTurn;
    private Vector2 _frontLook;

    // Quanto la testa è scesa verso quella di chi è accovacciato, da 0 a 1.
    private float _low;
    private float _lowLeft;

    // Saltando e cadendo (SNZ-118) la testa per la camera resta un po' indietro, e toccando terra la raggiunge: di quanto adesso, in
    // metri, e a che quota si vedeva il personaggio.
    private float _behind;
    private float _shownY = float.NaN;

    // Per quanti passi della fisica si segue ancora come chi è per aria: si vede fra gli ultimi due, quindi tocca terra dopo.
    private const int AloftSteps = 3;
    private int _aloft;

    // Scattando (SNZ-113) la testa per la camera parte con la velocità di prima, resta indietro e arriva dolce: di quanto adesso, a che
    // velocità andava, quanto conta ancora ciò che il corpo fa, e dove si vedeva.
    private Vector3 _lag;
    private float _ahead;
    private Vector3 _lagBase;
    private Vector3 _shownVelocity;
    private Vector3? _shownAt;
    private float _lagShare;

    // Chi scatta rallenta subito: guarda avanti di meno, se no conterebbero muri a cui non arriva.
    private const float DashLookShare = 0.5f;

    // Da dove parte la mira e verso dove: la spalla e il verso della vista di sempre, anche mentre la camera è girata.
    private Vector3 _aimFrom;

    // Mirando con l'arma (SNZ-20): a che punto è l'avvicinamento, da 0 a 1, e il campo visivo di sempre.
    private float _close;
    private Vector3 _aimForward;
    private Arm _aimArm;

    [Export]
    public NodePath PlayerPath { get; set; } = new();

    /// <summary>In quanto passa l'inclinazione di un colpo andato a segno (<see cref="Kick"/>), in secondi; di quanti gradi lo dice <c>parametri.json</c>.</summary>
    [Export]
    public float KickSeconds { get; set; }

    [Export]
    public NodePath PointerPath { get; set; } = new();

    /// <summary>Quanto sta indietro, in metri, quando non c'è un muro.</summary>
    [Export]
    public float Distance { get; set; }

    /// <summary>L'altezza del punto attorno a cui gira, la testa, dai piedi del personaggio.</summary>
    [Export]
    public float Height { get; set; }

    /// <summary>Di quanto scende quel punto quando il personaggio è accovacciato (SNZ-112).</summary>
    [Export]
    public float CrouchDrop { get; set; }

    /// <summary>In quanto scende e risale, partendo e arrivando piano.</summary>
    [Export]
    public float CrouchSeconds { get; set; }

    /// <summary>Di quanto, in secondi, la camera resta indietro a chi salta o cade (SNZ-118): lo stacco e l'arrivo non danno uno strappo.</summary>
    [Export]
    public float AirSoftSeconds { get; set; }

    /// <summary>Di quanto, in secondi, la camera resta indietro a chi scatta (SNZ-113): il corpo schizza via e lei lo raggiunge.</summary>
    [Export]
    public float DashSoftSeconds { get; set; }

    /// <summary>E di quanti metri al più.</summary>
    [Export]
    public float DashMostBehind { get; set; }

    /// <summary>Lo scarto di lato: la camera sta sopra la spalla, il personaggio dall'altra parte del mirino.</summary>
    [Export]
    public float ShoulderOffset { get; set; }

    [Export]
    public float ShoulderSwapSeconds { get; set; }

    /// <summary>Con la sensibilità a 1.</summary>
    [Export]
    public float MouseDegreesPerPixel { get; set; }

    /// <summary>Con la sensibilità a 1.</summary>
    [Export]
    public float StickYawDegreesPerSecond { get; set; }

    /// <summary>Con la sensibilità a 1.</summary>
    [Export]
    public float StickPitchDegreesPerSecond { get; set; }

    [Export]
    public float MinPitchDegrees { get; set; }

    [Export]
    public float MaxPitchDegrees { get; set; }

    [Export]
    public float StartPitchDegrees { get; set; }

    /// <summary>Il raggio della sfera che cerca i muri.</summary>
    [Export]
    public float WallRadius { get; set; }

    /// <summary>Quanto in fretta torna indietro dopo un muro (più alto, più in fretta).</summary>
    [Export]
    public float ReturnSpeed { get; set; }

    /// <summary>Quanto in fretta si avvicina per un muro (più alto, più in fretta); se la sfera lo tocca, subito.</summary>
    [Export]
    public float ApproachSpeed { get; set; }

    /// <summary>Quanto in fretta si scosta di lato da un muro, e torna sulla spalla.</summary>
    [Export]
    public float SideSpeed { get; set; }

    /// <summary>Al più quanti metri al secondo fa rispetto alla testa, se non la ferma un muro.</summary>
    [Export]
    public float MaxSpeed { get; set; }

    /// <summary>
    /// Al più quanti metri al secondo fa quando ciò che sta sopra la testa (un'architrave, un solaio) si mette fra lei e la camera:
    /// la camera lo attraversa in un attimo invece di saltare di qua. I muri la fermano sempre subito.
    /// </summary>
    [Export]
    public float UnderSpeed { get; set; }

    /// <summary>Di quanto guarda avanti: i muri attorno a dove sarà il personaggio fra tanti secondi contano già.</summary>
    [Export]
    public float LookAheadSeconds { get; set; }

    /// <summary>Per quanto aspetta, dopo che un muro l'ha avvicinata, prima di tornare indietro.</summary>
    [Export]
    public float ReturnDelaySeconds { get; set; }

    /// <summary>Sotto questa distanza dalla testa il corpo comincia a sparire.</summary>
    [Export]
    public float FadeStart { get; set; }

    /// <summary>Sotto questa distanza dalla testa il corpo non si vede più.</summary>
    [Export]
    public float FadeEnd { get; set; }

    [Export]
    public float BodyTurnDegreesPerSecond { get; set; }

    /// <summary>Dopo un colpo, per quanto il corpo resta girato verso la mira.</summary>
    [Export]
    public float AimHoldSeconds { get; set; }

    /// <summary>Fin dove cerca che cosa c'è sotto il mirino.</summary>
    [Export]
    public float AimRange { get; set; }

    /// <summary>Più vicino di così al personaggio il punto sotto il mirino non conta (<see cref="Aim.Towards"/>).</summary>
    [Export]
    public float AimMinDistance { get; set; }

    /// <summary>Mirando con l'arma, al più quanto sta indietro: la camera si avvicina al busto, restando in terza persona.</summary>
    [Export]
    public float WeaponDistance { get; set; }

    /// <summary>E al più quanto sta di lato.</summary>
    [Export]
    public float WeaponShoulder { get; set; }

    /// <summary>Di quanto scende, dalla testa verso il busto.</summary>
    [Export]
    public float WeaponDrop { get; set; }

    /// <summary>Il campo visivo mirando, in gradi.</summary>
    [Export]
    public float WeaponFov { get; set; }

    /// <summary>In quanto ci arriva, e torna.</summary>
    [Export]
    public float WeaponSeconds { get; set; }

    /// <summary>Quanto conta la sensibilità mirando.</summary>
    [Export]
    public float WeaponSensitivity { get; set; }

    /// <summary>Vero finché il personaggio mira con l'arma: lo dice chi combatte.</summary>
    public bool IsAimingWeapon { get; set; }

    /// <summary>Quanto è vicina per la mira con l'arma: 0 dov'è sempre, 1 al busto.</summary>
    public float WeaponShare => Mathf.SmoothStep(0f, 1f, _close);

    /// <summary>Quanto dura il mezzo giro della vista frontale, e quello del ritorno.</summary>
    [Export]
    public float FrontSeconds { get; set; }

    /// <summary>
    /// In quanto la camera si porta sul nemico agganciato (SNZ-267), in 1/s: a ogni fotogramma copre la parte 1 − e^(−rate·Δt) di ciò che manca,
    /// così l'aggancio arriva morbido e lo segue senza scatti.
    /// </summary>
    [Export]
    public float LockTurnRate { get; set; }

    /// <summary>
    /// Quanto, al più, si guarda in basso verso il nemico agganciato, in gradi (<c>combat.lockOnMaxDownDegrees</c>, lo dice <see cref="LockOnKeeper"/>): il nemico sta
    /// all'altezza del busto e l'orizzonte resta in vista, anche da vicino o se è più basso di chi lo guarda.
    /// </summary>
    public float LockMaxDownDegrees { get; set; }

    /// <summary>
    /// Il punto del nemico agganciato (SNZ-267), o <c>null</c>: lo dice <see cref="LockOnKeeper"/>. Finché c'è la camera lo segue da sé, e il mouse e
    /// la levetta non la girano (nella vista frontale sì, come sempre); il corpo si gira con lo sguardo (<see cref="BodyYaw"/>). Tolto, la camera resta
    /// dove si trova: torna libera senza scatti.
    /// </summary>
    public Vector3? LockedAt { get; set; }

    /// <summary>La spalla scelta: 1 la destra, -1 la sinistra.</summary>
    public int Shoulder { get; private set; } = 1;

    /// <summary>Dove guarda il giocatore: «avanti» per chi cammina. Nella vista frontale resta quella di prima.</summary>
    public float LookYaw => _yaw;

    public float LookPitch => _pitch;

    /// <summary>Vero finché si tiene la vista frontale.</summary>
    public bool FrontView { get; private set; }

    /// <summary>Se si può colpire: si è vivi e il puntatore è del gioco. Anche nella vista frontale.</summary>
    public bool CanAim => Captured && !IsDead;

    /// <summary>
    /// Se c'è il mirino: si può colpire e la camera è dietro la spalla, finito anche il ritorno dalla vista frontale.
    /// Senza, si colpisce dove guarda il corpo, che per il colpo non si gira.
    /// </summary>
    public bool HasCrosshair => CanAim && !FrontView && _front <= 0f;

    /// <summary>
    /// Un colpo di chi gioca è andato a segno: ciò che si vede si inclina di <paramref name="degrees"/> gradi e torna. La mira e dove guarda la camera
    /// non cambiano; 0 non fa niente.
    /// </summary>
    public void Kick(float degrees) => (_kick, _kicked) = (Mathf.DegToRad(degrees), 0f);

    /// <summary>Di quanto è inclinata adesso per un colpo, in radianti.</summary>
    public Vector3 Kicked
    {
        get
        {
            var left = Mathf.Max(0f, 1f - (_kicked / KickSeconds));
            return new Vector3(-1f, 0f, 0.6f) * (_kick * left * left);
        }
    }

    /// <summary>Quanto il corpo è trasparente adesso: 0 pieno, 1 non si vede.</summary>
    public float BodyTransparency => _transparency;

    /// <summary>Quanto dista la camera dalla testa, in metri.</summary>
    public float DistanceFromHead => GlobalPosition.DistanceTo(Head);

    public Control Crosshair => _crosshair ??= GetNode<Control>("Overlay/Crosshair");

    private bool Captured => _pointer is { Captured: true };

    private bool IsDead => _player is { IsDead: true };

    // Dove sta la spalla, di lato alla testa: la scelta o, cambiandola, un punto fra le due.
    private float ShoulderSide => ShoulderOffset * Mathf.Sin(_side * Mathf.Pi / 2f);

    // In prima persona dentro gli edifici (SNZ-161), se FirstPersonIndoors è acceso. Dentro: c'è un tetto sopra la testa e, guardando tutto intorno, quasi sempre un muro. Per uscire ne bastano meno, così sulla porta non si va avanti e indietro.
    private const int AroundRays = 16;
    private const float RoofMeters = 14f;
    private const float WallMeters = 16f;
    private const float EnterShare = 0.7f;
    private const float LeaveShare = 0.6f;
    private const int IndoorTicks = 6;
    private const float IndoorSeconds = 0.45f;
    private const float EyeUp = 0.06f;
    private const float EyeForward = 0.27f;
    private const float IndoorFov = 72f;
    private const float EyeOverNeck = 0.33f;
    private const float EyeSeconds = 0.05f;
    private const float WallGap = 0.12f;

    // Il passaggio (SNZ-165): nel primo terzo il corpo sfuma, a metà, quando non si vede, la testa si chiude (o si riapre) e il corpo va dove lo
    // mostra la prima persona, nell'ultimo terzo ricompare. Uscendo, lo stesso all'indietro.
    private const float PassingEdge = 1f / 3f;
    private const float HalfWay = 0.5f;

    private Skeleton3D? _skeleton;
    private int _headBone = -1;
    private Vector2 _eye;

    private float _usualFov;
    private float _indoor;
    private int _indoorTick;
    private bool _headHidden;
    private HeadShadow? _headShadow;

    /// <summary>
    /// Il flag di SNZ-161: entrando in un edificio si passa in prima persona, col proprio corpo. Spento finché non lo decide la persona; spento non
    /// cambia e non costa niente. Coi comandi di prova lo gira F4.
    /// </summary>
    [Export]
    public bool FirstPersonIndoors { get; set; }

    /// <summary>
    /// I tipi di luogo, con le parole della riga <c>tipo</c> dei <c>.livello</c>, in cui dentro un edificio si passa in prima persona (SNZ-165). Negli
    /// altri, come le stanze dei dungeon, si resta in terza persona anche sotto un soffitto: lì si combatte.
    /// </summary>
    [Export]
    public string[] FirstPersonPlaces { get; set; } = [];

    /// <summary>
    /// Vero mentre il personaggio tiene in mano la pergamena con la mappa del dungeon (SNZ-243): si passa in prima persona anche dove di solito non si
    /// passa (le stanze del dungeon), e chiudendola si torna com'era. Aprendola lo sguardo scende a <see cref="MapPitchDegrees"/>, sulla pergamena;
    /// chiudendola torna all'altezza di prima.
    /// </summary>
    public bool HoldsMap
    {
        get => _holdsMap;
        set
        {
            if (value && !_holdsMap)
            {
                (_pitchBeforeMap, _pitch) = (_pitch, ClampPitch(Mathf.DegToRad(MapPitchDegrees)));
            }
            else if (!value && _holdsMap)
            {
                _pitch = _pitchBeforeMap;
            }

            _holdsMap = value;
        }
    }

    /// <summary>
    /// Vero durante il lavoro a mano alla Fucina (SNZ-276): si passa agli occhi anche dove di solito non si passa, e lo sguardo lo guida il
    /// minigioco, postazione per postazione (<see cref="SetWorkLook"/>), senza i limiti della mira; il mouse e la levetta non girano la camera:
    /// lo sguardo intorno lo aggiunge il minigioco (SNZ-334).
    /// </summary>
    public bool IsAtWork { get; set; }

    /// <summary>Lo sguardo del lavoro a mano (SNZ-276), in radianti: senza i limiti di <see cref="MinPitchDegrees"/> e <see cref="MaxPitchDegrees"/>.</summary>
    public void SetWorkLook(float yaw, float pitch)
    {
        _yaw = Mathf.Wrap(yaw, -Mathf.Pi, Mathf.Pi);
        _pitch = Mathf.Clamp(pitch, -Mathf.Pi / 2f + WorkPitchMargin, Mathf.Pi / 2f - WorkPitchMargin);
    }

    // Lo sguardo del lavoro non arriva mai a guardare dritto in giù: la base della camera si piegherebbe.
    private const float WorkPitchMargin = 0.05f;

    /// <summary>Dove scende lo sguardo, in gradi, quando si estrae la mappa (SNZ-243): la pergamena tenuta con <c>map_hold</c> sta lì dagli occhi.</summary>
    [Export]
    public float MapPitchDegrees { get; set; }

    private bool _holdsMap;
    private float _pitchBeforeMap;

    /// <summary>Se nel luogo in cui si è entrati si passa in prima persona: lo dice <see cref="EnterPlace"/>.</summary>
    public bool FirstPersonHere { get; private set; }

    /// <summary>Se il personaggio è dentro un edificio; col flag spento non si guarda, ed è falso.</summary>
    public bool IsIndoors { get; private set; }

    /// <summary>Vero quando la vista è del tutto in prima persona.</summary>
    public bool IsFirstPerson => _indoor >= 1f;

    /// <summary>Si entra in <paramref name="level"/>, o in nessun luogo: lo dicono i luoghi del gioco e quelli di prova.</summary>
    public void EnterPlace(Level? level) =>
        FirstPersonHere = level is not null && FirstPersonPlaces.Any(word => LevelReader.TryKind(word, out var kind) && kind == level.Kind);

    // Quanta parte dei raggi attorno trova un muro, o 0 senza un tetto sopra.
    private float Enclosed(Vector3 head)
    {
        if (!IsBlocked(head, Vector3.Up * RoofMeters))
        {
            return 0f;
        }

        var walls = 0;
        for (var ray = 0; ray < AroundRays; ray++)
        {
            walls += IsBlocked(head, Vector3.Forward.Rotated(Vector3.Up, ray * Mathf.Tau / AroundRays) * WallMeters) ? 1 : 0;
        }

        return walls / (float)AroundRays;
    }

    private bool IsBlocked(Vector3 from, Vector3 way)
    {
        _wall.GlobalPosition = from;
        _wall.TargetPosition = way;
        _wall.ForceRaycastUpdate();
        return _wall.IsColliding();
    }

    // Dentro un edificio il braccio si accorcia fino agli occhi, e uscendo torna. La vista frontale e chi è morto restano in terza persona.
    private void LookFromTheEyes(float delta)
    {
        var eye = Eye(delta);
        _indoor = Mathf.MoveToward(_indoor, (IsIndoors || HoldsMap || IsAtWork) && !FrontView && !IsDead ? 1f : 0f, delta / IndoorSeconds);
        var share = Mathf.SmoothStep(0f, 1f, _indoor);
        _aimFrom = _aimFrom.Lerp(eye, share);
        Fov = Mathf.Lerp(Fov, IndoorFov, share); // da quello che c'è: mirando con l'arco è quello della mira
        GlobalPosition = GlobalPosition.Lerp(eye, share);
    }

    // Gli occhi vanno con la testa: correndo e scattando il busto si piega, e fermi a mezz'aria le passerebbero dietro. Verso l'alto stanno
    // al più poco sopra di lei. Dolce, così i passi non fanno ballare la vista; e mai dentro un muro.
    private Vector3 Eye(float delta)
    {
        _skeleton ??= _body!.GetNode<Skeleton3D>("Model/Skeleton3D");
        _headBone = _headBone < 0 ? _skeleton.FindBone("head") : _headBone;
        var forward = Vector3.Forward.Rotated(Vector3.Up, _yaw);
        var neck = (_skeleton.GlobalTransform * _skeleton.GetBoneGlobalPose(_headBone).Origin) - _body!.GlobalPosition;
        var usual = HeadHeight + EyeUp;
        var target = new Vector2(EyeForward + Mathf.Max(0f, neck.Dot(forward)), Mathf.Min(usual, neck.Y + EyeOverNeck) - usual);
        _eye = _indoor <= 0f ? target : _eye.Lerp(target, 1f - Mathf.Exp(-delta / EyeSeconds));
        var from = Head + (Vector3.Up * (EyeUp + _eye.Y));
        var ahead = IsBlocked(from, forward * (_eye.X + WallGap)) ? Mathf.Max(0f, from.DistanceTo(_wall.GetCollisionPoint()) - WallGap) : _eye.X;

        // Al lavoro (SNZ-276) la testa si china sull'incudine o sulla vasca, e il raggio tocca e non tocca: gli occhi si ritirano e tornano
        // avanti dolci, senza scatti (per un attimo possono sfiorare il pezzo).
        _ahead = IsAtWork ? Mathf.Lerp(_ahead, ahead, 1f - Mathf.Exp(-delta / EyeSeconds)) : ahead;
        return from + (forward * _ahead);
    }

    // In prima persona la testa si chiude nel collo, coi capelli, la barba e la faccia; l'ombra resta intera (HeadShadow).
    private void HideHead(bool hidden)
    {
        if (hidden == _headHidden)
        {
            return;
        }

        _headHidden = hidden;
        _skeleton!.SetBonePoseScale(_headBone, hidden ? Vector3.One * 0.001f : Vector3.One);
        _headShadow?.Stop();
        _headShadow = hidden ? HeadShadow.Cast(_skeleton, _headBone) : null;
    }

    private Vector3 Head => ShownPosition + _lag + (Vector3.Up * (HeadHeight + _behind));

    private Vector3 LowHead => ShownPosition + (Vector3.Up * (Height - CrouchDrop));

    private float HeadHeight => Height - (CrouchDrop * Mathf.SmoothStep(0f, 1f, _low));

    // Il personaggio si muove ai passi della fisica, la camera a ogni fotogramma: la posizione mostrata sta fra
    // gli ultimi due passi, se no su uno schermo a più di 60 Hz il corpo trema rispetto allo sfondo.
    private Vector3 ShownPosition => _before.Position.Lerp(_now.Position, (float)Engine.GetPhysicsInterpolationFraction());

    public override void _EnterTree()
    {
        _sweep = Sphere(WallRadius);
        _sweepAside = Sphere(WallRadius + SideGap);
        _touch = Sphere(WallRadius * 0.95f); // appoggiata a un muro non lo tocca
        _wall = new RayCast3D { Enabled = false, TopLevel = true, CollisionMask = CameraLayer };
        AddChild(_wall, false, InternalMode.Back);
    }

    public override void _ExitTree()
    {
        _sweep.Free();
        _sweepAside.Free();
        _touch.Free();
        _wall.Free();
    }

    private ShapeCast3D Sphere(float radius)
    {
        var sphere = new ShapeCast3D
        {
            Enabled = false,
            TopLevel = true,
            CollisionMask = CameraLayer,
            MaxResults = 1,
            TargetPosition = Vector3.Zero,
            Shape = new SphereShape3D { Radius = radius },
        };
        AddChild(sphere, false, InternalMode.Back);
        return sphere;
    }

    public override void _Ready()
    {
        TopLevel = true;
        _usualFov = Fov;
        foreach (var word in FirstPersonPlaces.Where(word => !LevelReader.TryKind(word, out _)))
        {
            GD.PushError($"[camera] FirstPersonPlaces: «{word}» non è un tipo di luogo dei .livello");
        }

        _pointer = GetNodeOrNull<PointerControl>(PointerPath);
        _player = GetNodeOrNull<PlayerController>(PlayerPath);
        if (_player is not null)
        {
            _body = _player.GetNode<Node3D>("Body");
            _shownParts.Add((_body, _body.Transform));
            _now = (_player.GlobalPosition, _player.Rotation.Y);
            _before = _now;
        }

        StartOn(CameraOptions.Current.Shoulder);
        _side = Shoulder;
        _arm = new Arm(ShoulderOffset * _side, Distance, 0f);
        SetLook(_now.Yaw, Mathf.DegToRad(StartPitchDegrees));
        Place(0f);
        MakeCurrent();
    }

    /// <summary>Porta lo sguardo in una direzione (radianti), per esempio arrivando in un luogo.</summary>
    public void SetLook(float yaw, float pitch)
    {
        _yaw = Mathf.Wrap(yaw, -Mathf.Pi, Mathf.Pi);
        _pitch = ClampPitch(pitch);
    }

    public override void _Input(InputEvent @event)
    {
        if (Captured && @event is InputEventMouseMotion motion)
        {
            // ScreenRelative: i pixel del mouse, senza la scala della finestra.
            Turn(-motion.ScreenRelative * Mathf.DegToRad(MouseDegreesPerPixel), CameraOptions.Current.MouseSensitivity);
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (FrontView && @event.IsActionReleased(FrontViewAction))
        {
            EndFrontView();
        }
        else if (Captured && !FrontView && @event is not InputEventJoypadButton && @event.IsActionPressed(SwapShoulderAction))
        {
            // Sul controller il dorsale cambia spalla al rilascio, se non si è usata un'abilità (SNZ-297): lo dice PlayerCombat.
            SwapShoulder();
        }
        else if (Captured && !FrontView && !IsDead && @event.IsActionPressed(FrontViewAction))
        {
            BeginFrontView();
        }
        else
        {
            return;
        }

        GetViewport().SetInputAsHandled();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_player is null)
        {
            return;
        }

        // Dopo il passo del personaggio, che nella scena viene prima.
        _before = _now;
        _now = (_player.GlobalPosition, _player.Rotation.Y);
        _aloft = _player.IsAirborne ? AloftSteps : Math.Max(0, _aloft - 1);
        if (_before.Position.DistanceTo(_now.Position) > 1f)
        {
            // Non ha camminato: è stato messo altrove (il rientro, una correzione dell'ospite).
            (_before, _shownY, _behind) = (_now, float.NaN, 0f);
            (_lag, _shownAt, _lagShare) = (Vector3.Zero, null, 0f);
        }

        _aimHold = Mathf.Max(0f, _aimHold - (float)delta);
        if (!FirstPersonIndoors)
        {
            IsIndoors = false;
        }
        else if (_indoorTick++ % IndoorTicks == 0)
        {
            IsIndoors = FirstPersonHere && Enclosed(_now.Position + (Vector3.Up * Height)) >= (IsIndoors ? LeaveShare : EnterShare);
        }
    }

    public override void _Process(double delta)
    {
        // Aprendo una schermata, perdendo il fuoco o morendo la vista frontale finisce, anche col tasto ancora giù.
        if (FrontView && (!Captured || IsDead))
        {
            EndFrontView();
        }

        if (CameraOptions.Current.Shoulder != _startShoulder)
        {
            StartOn(CameraOptions.Current.Shoulder);
        }

        if (Captured)
        {
            var stick = Input.GetVector(AimLeft, AimRight, AimUp, AimDown);
            stick *= stick.Length(); // poco inclinata, mira fine
            var degrees = new Vector2(-stick.X * StickYawDegreesPerSecond, -stick.Y * StickPitchDegreesPerSecond) * (float)delta;
            Turn(degrees * (Mathf.Pi / 180f), CameraOptions.Current.StickSensitivity);
        }

        if (LockedAt is { } locked)
        {
            FollowLock(locked, (float)delta);
        }

        Place((float)delta);
        Crosshair.Visible = HasCrosshair;
    }

    /// <summary>
    /// Dove guarda il corpo adesso: dove guarda il giocatore; dopo un colpo, ancora verso la mira. Nella vista
    /// frontale lo sguardo non cambia: il corpo finisce il giro che stava facendo e poi resta fermo, anche per gli altri.
    /// </summary>
    public float BodyYaw(float current, double delta)
    {
        var target = _aimHold > 0f ? AimFrom(_player!.GlobalPosition).Yaw : _yaw;
        return Mathf.Wrap(Mathf.RotateToward(current, target, Mathf.DegToRad(BodyTurnDegreesPerSecond) * (float)delta), -Mathf.Pi, Mathf.Pi);
    }

    /// <summary>
    /// Si colpisce ora da <paramref name="origin"/>: la direzione della mira, l'unica per ogni colpo, o <c>null</c> se
    /// adesso non si può mirare (<see cref="CanAim"/>). Col mirino il corpo ci resta girato per
    /// <see cref="AimHoldSeconds"/>; nella vista frontale è la stessa che si avrebbe senza, e il corpo resta com'è.
    /// </summary>
    public AimDirection? TakeAim(Vector3 origin)
    {
        if (!CanAim)
        {
            return null;
        }

        _aimHold = HasCrosshair ? AimHoldSeconds : 0f;
        return AimFrom(origin);
    }

    /// <summary>
    /// Ciò che sta sotto il mirino; nella vista frontale, ciò che ci starebbe lasciandola. Il raggio comincia alla profondità del personaggio (ciò che sta fra lui e la
    /// camera non è un bersaglio) e si ferma su ciò che ferma chi cammina, sul pavimento e sui nemici; il proprio
    /// corpo e i compagni li attraversa. Se comincia già dentro un nemico addosso, il punto è lì. Se non trova
    /// niente, è in fondo.
    /// </summary>
    public Vector3 AimPoint()
    {
        using var query = PhysicsRayQueryParameters3D.Create(_aimFrom, _aimFrom + (_aimForward * AimRange), BodiesLayer | CameraLayer);
        query.CollideWithAreas = true;
        query.HitFromInside = true;
        var crossed = new Godot.Collections.Array<Rid>();
        if (_player is not null)
        {
            crossed.Add(_player.GetRid());
        }

        while (true)
        {
            query.Exclude = crossed;
            var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
            if (hit.Count == 0)
            {
                return query.To;
            }

            // Di un'area conta solo il bersaglio di un nemico; di ciò in cui il raggio comincia (la normale è zero), anche.
            var isEnemy = hit["collider"].AsGodotObject() is Hurtbox { Combatant.Team: CombatTeam.Enemies };
            var isSolid = hit["collider"].AsGodotObject() is not Area3D && !hit["normal"].AsVector3().IsZeroApprox();
            if (isEnemy || isSolid)
            {
                return hit["position"].AsVector3();
            }

            crossed.Add(hit["rid"].AsRid());
        }
    }

    private AimDirection AimFrom(Vector3 origin)
    {
        var point = AimPoint();
        return Aim.Towards(ToCore(origin), ToCore(point), new AimDirection(_yaw, _pitch), AimMinDistance);
    }

    private void StartOn(CameraShoulder shoulder)
    {
        _startShoulder = shoulder;
        Shoulder = shoulder == CameraShoulder.Left ? -1 : 1;
    }

    /// <summary>Cambia spalla, se adesso si può: col puntatore al gioco e fuori dalla vista frontale. Vero se l'ha cambiata.</summary>
    public bool SwapShoulder()
    {
        if (!Captured || FrontView)
        {
            return false;
        }

        Shoulder = -Shoulder;
        return true;
    }

    private void BeginFrontView()
    {
        FrontView = true;
        _aimHold = 0f;
        if (_front <= 0f)
        {
            // Sempre dalla parte della spalla. A metà del ritorno invece si riparte da dov'è.
            _frontTurn = Mathf.Pi * Shoulder;
            _frontLook = Vector2.Zero;
        }
    }

    private void EndFrontView()
    {
        FrontView = false;
        if (_front >= 1f)
        {
            // Chi l'ha fatta girare a lungo non rivede tutti i giri: al più tre quarti, dalla parte da cui è venuta.
            var side = Mathf.Sign(_frontTurn);
            _frontLook.X = side * Mathf.Wrap(_frontLook.X * side, -1.5f * Mathf.Pi, 0.5f * Mathf.Pi);
        }
    }

    private float ClampPitch(float pitch) => Mathf.Clamp(pitch, Mathf.DegToRad(MinPitchDegrees), Mathf.DegToRad(MaxPitchDegrees));

    private void Turn(Vector2 radians, double sensitivity)
    {
        // Agganciati, lo sguardo lo porta il nemico: il mouse e la levetta non lo contrastano (SNZ-267). Al lavoro a mano lo guida il
        // minigioco, che col mouse e la levetta si guarda intorno da sé (SNZ-334).
        if (IsAtWork || (LockedAt is not null && !FrontView))
        {
            return;
        }

        radians *= (float)sensitivity * Mathf.Lerp(1f, WeaponSensitivity, WeaponShare);
        if (CameraOptions.Current.InvertY)
        {
            radians.Y = -radians.Y;
        }

        if (FrontView)
        {
            _frontLook = new Vector2(_frontLook.X + radians.X, ClampPitch(_pitch + _frontLook.Y + radians.Y) - _pitch);
        }
        else
        {
            SetLook(_yaw + radians.X, _pitch + radians.Y);
        }
    }

    // Lo sguardo va verso il nemico agganciato (SNZ-267), dalla testa, mai più in basso di LockMaxDownDegrees; se è quasi sopra o sotto, resta com'è.
    private void FollowLock(Vector3 at, float delta)
    {
        var way = at - Head;
        var flat = new Vector2(way.X, way.Z).Length();
        if (flat < LockNearMeters)
        {
            return;
        }

        var share = 1f - Mathf.Exp(-LockTurnRate * delta);
        var yaw = Mathf.Atan2(-way.X, -way.Z);
        var pitch = ClampPitch(Mathf.Max(Mathf.Atan2(way.Y, flat), -Mathf.DegToRad(LockMaxDownDegrees)));
        SetLook(Mathf.LerpAngle(_yaw, yaw, share), Mathf.Lerp(_pitch, pitch, share));
    }

    private void Place(float delta)
    {
        if (_player is null)
        {
            return;
        }

        // La vista frontale gira e basta: perno, distanza e spalla sono gli stessi per tutto il giro.
        _front = Mathf.MoveToward(_front, FrontView ? 1f : 0f, delta / FrontSeconds);
        var front = Mathf.SmoothStep(0f, 1f, _front);
        var basis = Basis.FromEuler(new Vector3(IsAtWork ? _pitch : ClampPitch(_pitch + (front * _frontLook.Y)), _yaw + (front * (_frontTurn + _frontLook.X)), 0f));
        Lower(_player.IsLow || WouldCoverHead(basis), delta);
        Soften(delta);
        Trail(delta);
        _lowLeft = _low > 0f ? UnderSeconds : Mathf.Max(0f, _lowLeft - delta);

        // Il cambio di spalla l'ha chiesto il giocatore: ha la sua durata, e il braccio lo segue senza ritardo.
        var swapped = -ShoulderSide;
        _side = Mathf.MoveToward(_side, Shoulder, 2f * delta / ShoulderSwapSeconds);
        swapped += ShoulderSide;
        _arm.Side += swapped;
        _aimArm.Side += swapped;
        _arm = Reach(basis, _arm, delta);

        // La mira è quella della vista di sempre: con la camera girata il suo braccio si cerca a parte.
        if (_front > 0f)
        {
            var usual = Basis.FromEuler(new Vector3(_pitch, _yaw, 0f));
            _aimArm = Reach(usual, _aimArm, delta);
            (_aimFrom, _aimForward) = (Head + (usual.X * _aimArm.Side), -usual.Z);
        }
        else
        {
            _aimArm = _arm;
            (_aimFrom, _aimForward) = (Head + (basis.X * _arm.Side), -basis.Z);
        }

        _kicked += delta;

        GlobalTransform = new Transform3D(basis * Basis.FromEuler(Kicked), Head + _arm.Offset(basis));
        ComeClose(basis, delta);
        if (_indoor > 0f || IsIndoors || HoldsMap || IsAtWork)
        {
            LookFromTheEyes(delta);
        }

        ShowPlayer();
    }

    // Mirando con l'arma il braccio si accorcia e scende verso il busto. Il posto di partenza è già libero dai muri, e quello di arrivo è più vicino
    // alla testa, sulla stessa spalla; in fondo una sfera controlla la strada. La mira parte da dove sta la camera.
    private void ComeClose(Basis view, float delta)
    {
        _close = Mathf.MoveToward(_close, IsAimingWeapon && !FrontView && _front <= 0f ? 1f : 0f, delta / WeaponSeconds);
        var share = WeaponShare;
        Fov = Mathf.Lerp(_usualFov, WeaponFov, share);
        if (share <= 0f)
        {
            return;
        }

        var near = new Arm(_arm.Side < 0f ? -WeaponShoulder : WeaponShoulder, WeaponDistance, 0f);
        var offset = _arm.Offset(view).Lerp(near.Offset(view) + (Vector3.Down * WeaponDrop), share);
        offset *= FreeFraction(Head, offset, _sweep, WallRadius);
        GlobalPosition = Head + offset;
        _aimFrom = GlobalPosition + (_aimForward * view.Z.Dot(offset));
    }

    // La testa scende e risale dolce. Chi corre sotto un ostacolo basso ci arriva prima che sia scesa tutta: allora sta sotto
    // l'ostacolo, con la sfera che non lo tocca. In piedi c'è sempre posto, e non si guarda.
    private void Lower(bool isLow, float delta)
    {
        _low = Mathf.MoveToward(_low, isLow ? 1f : 0f, delta / CrouchSeconds);
        if (_low is <= 0f or >= 1f)
        {
            return;
        }

        var lowest = ShownPosition + (Vector3.Up * (Height - CrouchDrop));
        var rise = HeadHeight - (Height - CrouchDrop);
        var free = FreeFraction(lowest, Vector3.Up * rise, _sweep, WallRadius);
        while (free < 1f && _low < 1f && HeadHeight - (Height - CrouchDrop) > rise * free)
        {
            _low = Mathf.Min(1f, _low + 0.02f);
        }
    }

    // A terra la quota si segue subito, come sempre, e ciò che manca si recupera. Scendendo la testa sta sopra il corpo: non oltre ciò
    // che c'è lì; salendo sta dov'è già passato.
    private void Soften(float delta)
    {
        var y = ShownPosition.Y;
        _behind = _aloft > 0 && !float.IsNaN(_shownY) ? Mathf.Clamp(_behind + _shownY - y, -MostBehind, MostBehind) : _behind;
        _shownY = y;
        _behind *= Mathf.Exp(-delta / AirSoftSeconds);
        if (Mathf.Abs(_behind) < 0.001f)
        {
            _behind = 0f;
        }
        else if (_behind > 0f)
        {
            _behind *= FreeFraction(ShownPosition + (Vector3.Up * HeadHeight), Vector3.Up * _behind, _sweep, WallRadius);
        }
    }

    // Scattando la camera non prende la velocità del corpo di colpo: parte con quella che aveva e la raggiunge. Resta dove il corpo è
    // già passato, e se lì c'è qualcosa (una porta che si chiude, uno spigolo) sta più vicina.
    private void Trail(float delta)
    {
        var shown = ShownPosition;
        var moved = _shownAt is { } last ? (shown - last) with { Y = 0f } : Vector3.Zero;
        _shownAt = shown;
        if (delta <= 0f)
        {
            return;
        }

        var fade = Mathf.Exp(-delta / DashSoftSeconds);
        if (_player!.IsDashing)
        {
            _lagBase = _lagShare < 1f ? _shownVelocity : _lagBase * fade;
            _lagShare = 1f;
        }
        else
        {
            _lagBase *= fade;
            _lagShare = _lagShare > 0.01f ? _lagShare * fade : 0f;
        }

        _shownVelocity = moved / delta;
        if (_lagShare <= 0f && _lag.IsZeroApprox())
        {
            _lag = Vector3.Zero;
            return;
        }

        _lag = ((_lag - ((moved - (_lagBase * delta)) * _lagShare)) * fade).LimitLength(DashMostBehind);
        _lag *= _lag.LengthSquared() > 1e-6f ? FreeFraction(shown + (Vector3.Up * (HeadHeight + _behind)), _lag, _sweep, WallRadius) : 1f;
    }

    // Chi esce da sotto un'architrave si alza quando lei è ancora fra lui e la camera: la testa resta bassa finché
    // da giù la via all'indietro è libera e da su no. Un soffitto non conta: copre solo chi guarda in giù, alto o basso.
    private bool WouldCoverHead(Basis view)
    {
        if (_low <= 0f)
        {
            return false;
        }

        var offset = view.Z with { Y = 0f } * _arm.Back;
        return FreeFraction(ShownPosition + (Vector3.Up * Height), offset, _sweep, WallRadius) < 1f && FreeFraction(Head, offset, _sweep, WallRadius) >= 1f;
    }

    // Il passo del braccio verso il posto migliore, a velocità limitata. Il posto è il più stretto fra quello di adesso e
    // quello di dove il personaggio sarà fra poco: così un muro o un'architrave trova la camera già vicina. Poi la sfera,
    // dalla testa alla camera: ciò che la ferma accorcia il braccio subito, quindi nei muri non si entra mai.
    private Arm Reach(Basis view, Arm arm, float delta)
    {
        var was = arm;
        arm.IsPassing = false;
        var shoulder = ShoulderSide;
        var (side, back) = BestPlace(view, Head, shoulder);
        var ahead = (_now.Position - _before.Position) * (Engine.PhysicsTicksPerSecond * LookAheadSeconds * (_player!.IsDashing ? DashLookShare : 1f));
        if (_aloft > 0 && ahead.Y < 0f)
        {
            // Cadendo la testa si ferma dove i piedi toccano terra: guardando più giù il braccio si accorcerebbe troppo, e per niente.
            _wall.GlobalPosition = ShownPosition + (Vector3.Up * WallRadius);
            _wall.TargetPosition = Vector3.Up * (ahead.Y - WallRadius);
            _wall.ForceRaycastUpdate();
            ahead.Y = _wall.IsColliding() ? Mathf.Min(0f, _wall.GetCollisionPoint().Y - ShownPosition.Y - Mathf.Max(0f, _behind)) : ahead.Y;
        }

        if (!ahead.IsZeroApprox())
        {
            // Chi si è appena abbassato fra poco avrà la testa già giù: da lì si guarda sotto l'architrave che ha davanti.
            var head = Head;
            var free = FreeFraction(head, ahead, _sweep, WallRadius);
            if (free < 1f && _player!.IsLow)
            {
                head = LowHead;
                free = FreeFraction(head, ahead, _sweep, WallRadius);
            }

            var open = free < 1f ? Mathf.Max(0f, free - (WallRadius / ahead.Length())) : 1f; // non fino a toccarlo
            var next = BestPlace(view, head + (ahead * open), shoulder);
            side = shoulder > 0f ? Mathf.Min(side, next.Side) : Mathf.Max(side, next.Side);
            back = Mathf.Min(back, next.Back);
        }

        var approach = 1f - Mathf.Exp(-ApproachSpeed * delta);
        var most = MaxSpeed * delta;
        arm.Side += Mathf.Clamp((side - arm.Side) * (1f - Mathf.Exp(-SideSpeed * delta)), -most, most);
        arm.Wait = Mathf.Max(0f, arm.Wait - delta);
        if (back < arm.Back)
        {
            arm.Back -= Mathf.Min((arm.Back - back) * approach, most);
            arm.Wait = ReturnDelaySeconds;
        }
        else if (arm.Wait <= 0f)
        {
            arm.Back += Mathf.Min((back - arm.Back) * (1f - Mathf.Exp(-ReturnSpeed * delta)), most);
        }

        var clear = FreeFraction(Head, arm.Offset(view), _sweep, WallRadius);
        if (clear >= 1f)
        {
            return arm;
        }

        // Allo spigolo di un passaggio la linea dritta può essere tagliata e quella dalla spalla no: vale la più lunga.
        var aside = view.X * arm.Side;
        var room = FreeFraction(Head, aside, _sweep, WallRadius) < 1f ? 0f : Mathf.Min(arm.Back, RoomBehind(view, Head, arm.Side));
        if (room >= arm.Back)
        {
            return arm;
        }

        var stopped = room > arm.Back * clear ? new Arm(arm.Side, room, ReturnDelaySeconds) : new Arm(arm.Side * clear, arm.Back * clear, ReturnDelaySeconds);
        stopped = Nearest(view, arm, stopped, shoulder);
        // Un'architrave o un solaio si sono messi in mezzo d'un tratto: si passa sotto in fretta, arrivando piano, invece di saltare.
        var under = was with { Side = SideWhenLow(view, was) };
        var gap = under.Offset(view).Length() - stopped.Offset(view).Length();
        if (_lowLeft <= 0f || gap <= (was.IsPassing ? UnderEnd : UnderStart) || !IsFromAbove(view, under))
        {
            return stopped;
        }

        var share = Mathf.Min(1f - Mathf.Exp(-UnderEase * delta), UnderSpeed * delta / gap);
        return new Arm(Mathf.Lerp(under.Side, stopped.Side, share), Mathf.Lerp(under.Back, stopped.Back, share), ReturnDelaySeconds) { IsPassing = true };
    }

    // Fermata da un muro, la camera non salta dove il muro la lascia ma sta dove si sposta meno: accanto a un muro lungo la linea di vista, girando
    // di un grado il posto scelto entra nel muro di un dito, e tagliare il braccio in fondo lo accorcerebbe di metri in un fotogramma. Basta scostarsi
    // di un dito verso l'altra spalla (SNZ-116). Fra i posti liberi vale quello più vicino a dov'era: nei muri non si entra mai, e il braccio non salta.
    private Arm Nearest(Basis view, Arm was, Arm stopped, float shoulder)
    {
        var cost = Mathf.Sqrt(Mathf.Pow(was.Side - stopped.Side, 2f) + Mathf.Pow(was.Back - stopped.Back, 2f));
        var to = -shoulder * FreeFraction(Head, view.X * -shoulder, _sweepAside, WallRadius + SideGap);
        for (var step = 1; step <= NearestSteps; step++)
        {
            var side = Mathf.Lerp(was.Side, to, step / (float)NearestSteps);
            var moved = Mathf.Abs(side - was.Side);
            if (moved >= cost)
            {
                break;
            }

            if (FreeFraction(Head, view.X * side, _sweep, WallRadius) < 1f)
            {
                continue;
            }

            var back = Mathf.Min(was.Back, RoomBehind(view, Head, side));
            var away = Mathf.Sqrt((moved * moved) + Mathf.Pow(was.Back - back, 2f));
            if (away < cost)
            {
                (cost, stopped) = (away, new Arm(side, back, ReturnDelaySeconds));
            }
        }

        return stopped;
    }

    // Di lato i muri fermano la camera sempre subito: quanto della spalla resta, all'altezza di chi è accovacciato,
    // perché anche la via all'indietro sia libera.
    private float SideWhenLow(Basis view, Arm arm)
    {
        var side = arm.Side * FreeFraction(LowHead, view.X * arm.Side, _sweepAside, WallRadius + SideGap);
        var behind = view.Z with { Y = 0f } * arm.Back;
        for (var step = SideSteps; step > 0; step--)
        {
            var aside = side * step / SideSteps;
            if (FreeFraction(LowHead + (view.X * aside), behind, _sweep, WallRadius) >= 1f)
            {
                return aside;
            }
        }

        return 0f;
    }

    // Vero se ciò che ferma il braccio sta solo in alto: all'altezza di chi è accovacciato la via all'indietro è libera.
    // Guardando in su no: la camera sta in basso, e ciò che la ferma è il pavimento.
    private bool IsFromAbove(Basis view, Arm arm)
    {
        var offset = arm.Offset(view);
        return offset.Y >= -CrouchDrop && FreeFraction(LowHead + (view.X * arm.Side), view.Z with { Y = 0f } * arm.Back, _sweep, WallRadius) >= 1f && FreeFraction(Head, offset, _sweep, WallRadius) < 1f;
    }

    // Il posto della camera per una testa ferma lì: la spalla scelta, se dietro la distanza c'è tutta; se no ci si scosta dal
    // muro, al più fino all'altra spalla, il meno possibile per avere quasi tutto lo spazio che si può avere.
    private (float Side, float Back) BestPlace(Basis view, Vector3 head, float shoulder)
    {
        var from = shoulder * FreeFraction(head, view.X * shoulder, _sweepAside, WallRadius + SideGap);
        Span<float> rooms = stackalloc float[SideSteps + 1];
        rooms[0] = RoomBehind(view, head, from);
        if (rooms[0] >= Distance)
        {
            return (from, rooms[0]);
        }

        var to = -shoulder * FreeFraction(head, view.X * -shoulder, _sweepAside, WallRadius + SideGap);
        var best = rooms[0];
        for (var step = 1; step <= SideSteps && best < Distance; step++)
        {
            rooms[step] = RoomBehind(view, head, Mathf.Lerp(from, to, step / (float)SideSteps));
            best = Mathf.Max(best, rooms[step]);
        }

        var enough = best - SpareMeters;
        if (rooms[0] >= enough)
        {
            return (from, rooms[0]);
        }

        // Fra l'ultimo posto stretto e il primo che basta, a metà per volta.
        var last = 1;
        while (rooms[last] < enough)
        {
            last++;
        }

        var (narrow, wide) = ((last - 1) / (float)SideSteps, last / (float)SideSteps);
        for (var halving = 0; halving < 5; halving++)
        {
            var middle = (narrow + wide) / 2f;
            (narrow, wide) = RoomBehind(view, head, Mathf.Lerp(from, to, middle)) >= enough ? (narrow, middle) : (middle, wide);
        }

        var side = Mathf.Lerp(from, to, wide);
        return (side, RoomBehind(view, head, side));
    }

    private float RoomBehind(Basis view, Vector3 head, float side) =>
        Distance * FreeFraction(head + (view.X * side), view.Z * Distance, _sweep, WallRadius);

    private void ShowPlayer()
    {
        // In prima persona il corpo resta indietro quanto la camera: scattando non le passa davanti.
        var away = _indoor >= HalfWay;
        // In prima persona il corpo guarda dove guarda la camera, a ogni fotogramma: il suo giro vero va a passi di fisica e, indietro rispetto agli occhi,
        // fa ondeggiare mani e pergamena a ogni scatto del mouse (SNZ-264).
        var yaw = away ? _yaw : Mathf.LerpAngle(_before.Yaw, _now.Yaw, (float)Engine.GetPhysicsInterpolationFraction());
        var shown = _player!.GlobalTransform.AffineInverse() * new Transform3D(new Basis(Vector3.Up, yaw), away ? ShownPosition + _lag + (Vector3.Up * _behind) : ShownPosition);
        foreach (var (node, rest) in _shownParts)
        {
            node.Transform = shown * rest;
        }

        // Anche a trasparenza ferma, finché c'è: un modulo montato in quel momento sfuma col resto.
        // Entrando e uscendo il corpo sfuma col passaggio, e la testa cambia solo quando lui non si vede (SNZ-165).
        HideHead(away);
        var passing = Mathf.Clamp(Mathf.Min(_indoor, 1f - _indoor) / PassingEdge, 0f, 1f);
        var near = Mathf.Clamp(Mathf.InverseLerp(FadeStart, FadeEnd, DistanceFromHead), 0f, 1f) * (1f - WeaponShare);
        var transparency = away ? passing : Mathf.Max(near, passing);
        if (transparency > 0f || _transparency > 0f)
        {
            BodyFade.Show(_body!, transparency);
        }

        _transparency = transparency;
    }

    // Quanta parte di `motion` la sfera percorre prima di ciò che ferma la camera. CastMotion, a certi angoli
    // rispetto a un muro, non lo vede e lo attraversa. Perciò due controlli esatti: il raggio del centro, che dice
    // dove la sfera toccherebbe la faccia davanti, e all'arrivo se la sfera tocca altro (uno spigolo, il soffitto).
    private float FreeFraction(Vector3 from, Vector3 motion, ShapeCast3D sweep, float radius)
    {
        if (motion.IsZeroApprox())
        {
            return 1f;
        }

        sweep.GlobalPosition = from;
        sweep.TargetPosition = motion;
        sweep.ForceShapecastUpdate();
        var free = sweep.GetClosestCollisionSafeFraction();

        var (length, direction) = (motion.Length(), motion.Normalized());
        _wall.GlobalPosition = from;
        _wall.TargetPosition = direction * (length + RayBeyond);
        _wall.ForceRaycastUpdate();
        if (_wall.IsColliding() && -direction.Dot(_wall.GetCollisionNormal()) is > 0f and var slope)
        {
            // Vale solo se la faccia arriva fin lì: di sbieco la sfera ne tocca il piano ben prima del punto del raggio, e
            // accanto a una porta o sotto l'orlo di un soffitto in quel punto il muro può non esserci.
            var touch = from.DistanceTo(_wall.GetCollisionPoint()) - (radius / slope);
            if (touch < length * free && IsTouching(from + (direction * (touch + (0.1f * radius / slope)))))
            {
                free = Mathf.Max(0f, touch / length);
            }
        }

        if (!IsTouching(from + (motion * free)))
        {
            return free;
        }

        var (clear, touching) = (0f, free);
        for (var halving = 0; halving < 7; halving++)
        {
            var middle = (clear + touching) / 2f;
            (clear, touching) = IsTouching(from + (motion * middle)) ? (clear, middle) : (middle, touching);
        }

        return clear;
    }

    private bool IsTouching(Vector3 at)
    {
        _touch.GlobalPosition = at;
        _touch.ForceShapecastUpdate();
        return _touch.IsColliding();
    }

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);

    /// <summary>Dove sta la camera rispetto alla testa: di lato, indietro, e quanto aspetta prima di tornare indietro.</summary>
    private struct Arm(float side, float back, float wait)
    {
        public float Side = side;
        public float Back = back;
        public float Wait = wait;

        // Sta passando sotto qualcosa che si è messo fra la testa e la camera.
        public bool IsPassing = false;

        public readonly Vector3 Offset(Basis view) => (view.X * Side) + (view.Z * Back);
    }
}
