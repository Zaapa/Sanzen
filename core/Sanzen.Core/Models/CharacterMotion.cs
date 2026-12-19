using System.Numerics;
using Sanzen.Core.Common;

namespace Sanzen.Core.Models;

/// <summary>
/// La posa di un personaggio mentre si gioca (ARCHITETTURA §7.4, «Le animazioni in gioco»): mischia le animazioni
/// secondo come si muove, coi passi al ritmo della velocità, e gira le gambe verso dove va lasciando busto e testa
/// verso la mira. Non decide niente del gioco: legge una velocità e dà delle rotazioni. Ogni osso resta nei
/// <see cref="BendLimits"/>.
/// </summary>
public sealed class CharacterMotion
{
    public const string Idle = "idle";
    public const string Walk = "walk";
    public const string Run = "run";
    public const string CrouchIdle = "crouch_idle";
    public const string CrouchWalk = "crouch_walk";
    public const string Slide = "slide";
    public const string WalkLeft = "walk_left";
    public const string WalkRight = "walk_right";
    public const string Attack = "attack";

    // I colpi con l'arma dopo il primo, e quello che la estrae. Chi non li ha ripete il primo.
    public const string SecondAttack = "attack_2";
    public const string ThirdAttack = "attack_3";
    public const string DrawAttack = "attack_draw";

    /// <summary>Estrarre la pergamena della mappa (SNZ-243).</summary>
    public const string MapDraw = MapMotion.Draw;

    /// <summary>Tenerla in mano.</summary>
    public const string MapHold = MapMotion.Hold;

    /// <summary>Riporla.</summary>
    public const string MapStow = MapMotion.Stow;

    /// <summary>Le pose del lavoro a mano (SNZ-276, <c>base_fucina.bbmodel</c> di SNZ-277): il mantice, una volta.</summary>
    public const string ForgeBellows = "forge_bellows";

    /// <summary>La colata: la pinza col crogiolo che gira.</summary>
    public const string ForgePour = "forge_pour";

    /// <summary>Un colpo di martello, che batte a 0,1 s.</summary>
    public const string ForgeHammer = "forge_hammer";

    /// <summary>Il pezzo giù nell'acqua.</summary>
    public const string ForgeQuench = "forge_quench";

    /// <summary>Il pezzo su dall'acqua.</summary>
    public const string ForgeQuenchLift = "forge_quench_lift";

    /// <summary>Un tratto della lama sulla mola.</summary>
    public const string ForgeGrind = "forge_grind";

    /// <summary>Un colpo piccolo sul ribattino.</summary>
    public const string ForgeRivet = "forge_rivet";

    /// <summary>Un tratto della corda dell'arco.</summary>
    public const string ForgeString = "forge_string";

    /// <summary>Le pose del lavoro a mano nel Laboratorio (SNZ-284, <c>base_laboratorio.bbmodel</c> di SNZ-285): il pestello, in ciclo, che batte a 0,4 s.</summary>
    public const string AlchGrind = "alch_grind";

    /// <summary>Il mestolo che gira nel calderone, in ciclo, col soffietto nella sinistra.</summary>
    public const string AlchStir = "alch_stir";

    /// <summary>La spinta sul soffietto, solo la sinistra: sopra <see cref="AlchStir"/> (<see cref="PlayForgeOver"/>).</summary>
    public const string AlchBlow = "alch_blow";

    /// <summary>La boccetta sotto il becco dell'alambicco.</summary>
    public const string AlchDistillPlace = "alch_distill_place";

    /// <summary>La boccetta via dal becco.</summary>
    public const string AlchDistillRemove = "alch_distill_remove";

    /// <summary>La boccetta piena davanti agli occhi, la sinistra mette il tappo.</summary>
    public const string AlchCork = "alch_cork";

    /// <summary>
    /// Il bere una pozione (SNZ-383, in <c>base_laboratorio.bbmodel</c>): la destra porta la fialetta alla bocca e la testa va indietro, poi torna giù.
    /// Si fa come un gesto del lavoro a mano (<see cref="PlayForge"/>): busto e braccia, mentre le gambe camminano.
    /// </summary>
    public const string PotionDrink = "potion_drink";

    public const string Guard = "guard";
    public const string JabLeft = "jab_left";
    public const string JabRight = "jab_right";
    public const string Death = "death";

    // Il salto da fermi, in corsa e l'atterraggio (SNZ-118).
    public const string Jump = "jump";
    public const string Leap = "leap";
    public const string Land = "land";

    // Il dash in avanti e di lato, e quello all'indietro (SNZ-113).
    public const string Dash = "dash";
    public const string DashBack = "dash_back";

    // Il KO (SNZ-203, le clip di SNZ-205): la caduta, a terra fermo, lo strisciare, il rialzarsi; e chi rianima. Chi non le ha cade come
    // da morto, e resta in quella posa.
    public const string KoFall = "ko_fall";
    public const string KoIdle = "ko_idle";
    public const string KoCrawl = "ko_crawl";
    public const string KoRise = "ko_rise";
    public const string Revive = "revive";

    // Il posto della corsa e del passo da accovacciati in _steps, dopo le tre camminate.
    private const int RunStep = 3;
    private const int CrouchStep = 4;

    // Sotto questa velocità, in metri al secondo, si sta fermi.
    private const float StillSpeed = 0.15f;
    private bool _wasWalking;

    // Di lato esatto avanti e indietro si equivalgono: un margine, se no una direzione che trema li scambia.
    private const float BackwardFrom = 110f;
    private const float ForwardFrom = 95f;
    private const float ReverseMargin = 0.1f;

    // Quanto può pendere, in radianti, il terreno a cui ci si adagia scivolando.
    private const float MostIncline = 0.8f;

    // Un ciclo di ko_crawl porta avanti la mano a terra di tante unità del modello (gioco/asset/ELENCO.md, SNZ-205): sedici fanno un metro
    // del modello. Strisciando la clip va a questo passo, perché la mano non scivoli.
    private const float CrawlCycleUnits = 6.9f;
    private const float UnitsPerMeter = 16f;

    private readonly PoseRig _rig;
    private readonly MotionSettings _settings;
    private readonly PoseClip _idle;
    private readonly PoseClip _crouchIdle;
    private readonly PoseClip _slide;
    private readonly PoseClip[] _steps;
    private readonly Vector2[] _strides;
    private readonly PoseClip _death;
    private readonly PoseClip? _koFall;
    private readonly PoseClip? _koIdle;
    private readonly PoseClip? _koCrawl;
    private readonly PoseClip? _koRise;
    private readonly PoseClip? _revive;
    private readonly float _crawlStride;
    private readonly HitMotion _hits;
    private readonly AirMotion _air;
    private readonly DashMotion _dash;
    private readonly DrawMotion _draw;
    private readonly ShieldMotion _shield;
    private readonly MapMotion _map;
    private readonly ForgeMotion _forge;
    private readonly IReadOnlyDictionary<string, PoseClip> _clips;
    private readonly Soles _soles;
    private readonly int _pelvis;
    private readonly int _torso;
    private readonly int _head;
    private readonly int[] _thighs;
    private readonly bool[] _isOfLegs;

    private readonly Quaternion[] _rotations;
    private readonly Vector3[] _positions;
    private readonly ModelPose[] _posed;
    private readonly bool[] _onGround = [true, true];

    // Il peso dei passi, nell'ordine di _steps; ciò che manca a 1 è di idle.
    private readonly float[] _weights = new float[5];
    private bool _backward;
    private bool _reversed;
    private bool _running;
    private bool _started;
    private bool _wasSliding;
    private float _incline;
    private float _lowTime;
    private float _idleTime;
    private float _crouchTime;
    private float _slideTime;
    private float _slideLinear;
    private float _deathTime;
    private float _dying;
    private float _crawlTime;
    private float _crawling;
    private float _riseTime = -1f;
    private bool _wasDown;
    private float _reviveTime;
    private float _reviving;

    private CharacterMotion(PoseRig rig, IReadOnlyDictionary<string, PoseClip> clips, Soles soles, float scale, MotionSettings settings)
    {
        _rig = rig;
        _clips = clips;
        _settings = settings;
        _soles = soles;
        _idle = clips[Idle];
        _crouchIdle = clips.GetValueOrDefault(CrouchIdle) ?? _idle;

        // Chi non sa scivolare lo fa accovacciato.
        _slide = clips.GetValueOrDefault(Slide) ?? _crouchIdle;

        // Chi non ha la sua corsa corre coi passi della camminata, più in fretta; e così chi non sa accovacciarsi.
        _steps = [clips[Walk], clips[WalkLeft], clips[WalkRight], clips.GetValueOrDefault(Run) ?? clips[Walk], clips.GetValueOrDefault(CrouchWalk) ?? clips[Walk]];
        _death = clips[Death];
        (_koFall, _koIdle, _koCrawl) = (clips.GetValueOrDefault(KoFall), clips.GetValueOrDefault(KoIdle), clips.GetValueOrDefault(KoCrawl));
        (_koRise, _revive) = (clips.GetValueOrDefault(KoRise), clips.GetValueOrDefault(Revive));
        _crawlStride = CrawlCycleUnits / UnitsPerMeter * scale;
        _pelvis = rig.Find("pelvis");
        _torso = rig.Find("torso");
        _head = rig.Find("head");
        _thighs = [rig.Find("thigh_l"), rig.Find("thigh_r")];
        _rotations = [.. rig.Names.Select(_ => Quaternion.Identity)];
        _positions = new Vector3[rig.Names.Count];
        _isOfLegs = [.. rig.Names.Select(name => name is "pelvis" or "thigh_l" or "thigh_r" or "shin_l" or "shin_r" or "foot_l" or "foot_r")];
        PoseClip[] attacks = clips.TryGetValue(SecondAttack, out var second) && clips.TryGetValue(ThirdAttack, out var third) ? [clips[Attack], second, third] : [clips[Attack]];
        _hits = new HitMotion(rig, attacks, clips.GetValueOrDefault(DrawAttack), clips[Guard], clips[JabRight], clips[JabLeft], _pelvis, settings);
        _air = new AirMotion(rig, clips.GetValueOrDefault(Jump), clips.GetValueOrDefault(Leap), clips.GetValueOrDefault(Land), settings);
        _dash = new DashMotion(rig, clips.GetValueOrDefault(Dash), clips.GetValueOrDefault(DashBack), settings);
        _draw = new DrawMotion(rig);
        _shield = new ShieldMotion(rig, clips);
        _map = new MapMotion(rig, clips, settings);
        _forge = new ForgeMotion(rig, clips, settings);
        _posed = new ModelPose[rig.Names.Count];
        _strides = [.. _steps.Select(clip => soles.SpeedOf(clip) * clip.Length * scale)];
    }

    /// <summary>Per ogni osso, la rotazione dal riposo.</summary>
    public IReadOnlyList<Quaternion> Rotations => _rotations;

    /// <summary>Per ogni osso, lo spostamento dal riposo, in metri del modello.</summary>
    public IReadOnlyList<Vector3> Positions => _positions;

    /// <summary>Vero se il personaggio è morto: cade e resta a terra; tornato falso si rialza.</summary>
    public bool IsDead { get; set; }

    /// <summary>
    /// Vero se il personaggio è KO (SNZ-203): cade (<c>ko_fall</c>) e resta a terra (<c>ko_idle</c>); se si muove striscia (<c>ko_crawl</c>, al
    /// passo della clip). Tornato falso, e non morto, si rialza (<c>ko_rise</c>). Senza quelle clip cade come da morto e ne tiene la posa.
    /// </summary>
    public bool IsDown { get; set; }

    /// <summary>Vero mentre rianima un compagno KO (SNZ-203): in ginocchio, le mani sulla sua schiena (<c>revive</c>).</summary>
    public bool IsReviving { get; set; }

    /// <summary>La velocità, in metri al secondo, a cui <c>ko_crawl</c> striscia senza che le mani scivolino; 0 se non c'è.</summary>
    public float CrawlSpeed => _koCrawl is null ? 0f : _crawlStride / _koCrawl.Length;

    /// <summary>Vero se ha un'arma in mano: il colpo è quello con l'arma, se no un pugno.</summary>
    public bool IsArmed { get; set; }

    /// <summary>Vero se l'arma che porta va in mano, falso se va riposta: ci arriva col suo gesto (<see cref="CarryWeapon"/>), e chi compare così ce l'ha già.</summary>
    public bool IsWeaponDrawn { get; set; }

    /// <summary>Dov'è l'arma con cui colpisce: vero in mano, o quasi, falso riposta. Dove sta ogni arma lo dice <see cref="WeaponAt"/>.</summary>
    public bool IsWeaponInHand => _draw.IsInHand;

    /// <summary>Quanto conta il gesto di estrarla o di riporla, da 0 a 1.</summary>
    public float DrawWeight => _draw.Weight;

    /// <summary>Vero se tiene lo scudo alzato (SNZ-190): busto e braccia in guardia, sopra il passo. Chi non ha <c>shield_hold</c> non lo mostra.</summary>
    public bool IsGuarding { get; set; }

    /// <summary>Quanto conta lo scudo alzato sulla posa, da 0 a 1.</summary>
    public float ShieldWeight => _shield.Weight;

    /// <summary>L'animazione dello scudo che si vede adesso; <c>null</c> se è giù.</summary>
    public string? Shield => _shield.Playing;

    /// <summary>
    /// Vero se tiene in mano la pergamena con la mappa del dungeon (SNZ-243): busto e braccia la estraggono (<c>map_draw</c>) e la tengono
    /// (<c>map_hold</c>), sopra il passo; tornato falso la ripongono (<c>map_stow</c>). Chi non ha <c>map_hold</c> non cambia posa.
    /// </summary>
    public bool IsHoldingMap { get; set; }

    /// <summary>Quanto conta la pergamena sulla posa, da 0 a 1.</summary>
    public float MapWeight => _map.Weight;

    /// <summary>Il gesto della pergamena che si vede adesso (<see cref="MapDraw"/>, <see cref="MapHold"/> o <see cref="MapStow"/>); <c>null</c> se non c'è.</summary>
    public string? MapGesture => _map.Playing;

    /// <summary>A che punto è <see cref="MapGesture"/>, in secondi: per <see cref="MapScrollOpening"/>.</summary>
    public float MapTime => _map.Time;

    /// <summary>La posa del lavoro a mano che si vede adesso (una delle clip <c>forge_</c>, SNZ-276); <c>null</c> se non c'è.</summary>
    public string? ForgeGesture => _forge.Playing;

    /// <summary>Quanto conta la posa del lavoro a mano, da 0 a 1.</summary>
    public float ForgeWeight => _forge.Weight;

    /// <summary>A che punto è <see cref="ForgeGesture"/>, in secondi.</summary>
    public float ForgeTime => _forge.Time;

    /// <summary>Vero se il corpo è basso (SNZ-112): si abbassa e si rialza in <see cref="MotionSettings.CrouchSeconds"/>; chi lo è già quando compare è basso da subito.</summary>
    public bool IsLow { get; set; }

    /// <summary>Quanto è abbassato, da 0 (in piedi) a 1.</summary>
    public float LowWeight => _lowTime * _lowTime * (3f - (2f * _lowTime));

    /// <summary>Vero mentre scivola (SNZ-119): la posa arriva in <see cref="MotionSettings.SlideInSeconds"/>, coi piedi verso dove va, e chi scivola già quando compare ci è da subito.</summary>
    public bool IsSliding { get; set; }

    /// <summary>Quanto dura una scivolata di questo personaggio: l'animazione si allunga o si accorcia per finire con lei.</summary>
    public float SlideSeconds { get; set; }

    /// <summary>Quanto conta la scivolata, da 0 a 1.</summary>
    public float SlideWeight => _slideLinear * _slideLinear * (3f - (2f * _slideLinear));

    /// <summary>Vero mentre scatta (SNZ-113): la posa arriva in <see cref="MotionSettings.DashInSeconds"/>, pendendo verso dove va, e sta sopra tutte le altre, anche in volo, tranne la morte.</summary>
    public bool IsDashing { get; set; }

    /// <summary>Quanto dura un dash di questo personaggio: l'animazione dura quanto lui.</summary>
    public float DashSeconds { get; set; }

    /// <summary>Quanto conta il dash, da 0 a 1.</summary>
    public float DashWeight => _dash.Weight;

    /// <summary>Vero se non ha un pavimento sotto i piedi (SNZ-118): chi lo è già quando compare è in volo da subito.</summary>
    public bool IsAirborne { get; set; }

    /// <summary>A quanto sale, in metri al secondo; negativo cadendo.</summary>
    public float VerticalSpeed { get; set; }

    /// <summary>A quanto si stacca da terra questo personaggio quando salta, in metri al secondo.</summary>
    public float TakeOffSpeed { get; set; }

    /// <summary>E quanto dura un suo salto, dove il terreno è piano.</summary>
    public float FlightSeconds { get; set; }

    /// <summary>Quanto conta il volo, da 0 a 1.</summary>
    public float AirWeight => _air.Weight;

    /// <summary>A che punto è il volo: 0 lo stacco, mezzo la cima, 1 l'arrivo.</summary>
    public float AirPhase => _air.Phase;

    /// <summary>Quanto il volo è la falcata di chi corre, da 0 (a gambe unite) a 1.</summary>
    public float LeapShare => _air.LeapShare;

    /// <summary>Quanto conta l'atterraggio, da 0 a 1.</summary>
    public float LandWeight => _air.LandWeight;

    /// <summary>Quanto forte è arrivato a terra in questo passo, dove 1 è un salto sul piano; 0 se non è arrivato.</summary>
    public float Touchdown => _air.Touchdown;

    /// <summary>Di quanto sale il terreno dove va, in radianti; negativo scendendo. Scivolando il corpo ci si adagia.</summary>
    public float Incline { get; set; }

    /// <summary>Vero mentre il colpo è in corso.</summary>
    public bool IsAttacking => Hit is not null;

    /// <summary>Vero nel tempo in cui la lama taglia: è lì che lascia la scia.</summary>
    public bool IsCutting => _draw.StrikesWithIt && _hits.Cut is { } cut && _hits.Time >= cut.From && _hits.Time <= cut.To && !_hits.IsHeld;

    /// <summary>Fra quanti secondi la lama del colpo in corso arriva; 0 o meno se è già arrivata, <c>null</c> se non c'è un colpo con l'arma.</summary>
    public float? SecondsToContact => _draw.StrikesWithIt && _hits.Cut is { } cut ? cut.Contact - _hits.Time : null;

    /// <summary>Vero se il colpo in corso è quello che chiude la fila, il più pesante.</summary>
    public bool IsHeavyHit => _hits.IsLast;

    /// <summary>Quante armi ha addosso (<see cref="CarryWeapon"/>).</summary>
    public int WeaponCount => _draw.Count;

    /// <summary>L'animazione del colpo in corso (<c>attack</c> e i suoi seguenti, <c>jab_right</c> o <c>jab_left</c>), o <c>null</c>.</summary>
    public string? Hit => _hits.Playing;

    /// <summary>Quanto contano i passi, da 0 (fermo) a 1: camminata, corsa e passo da accovacciati insieme.</summary>
    public float StepWeight => _weights[0] + _weights[1] + _weights[2] + _weights[RunStep] + _weights[CrouchStep];

    /// <summary>Quanto conta la corsa, da 0 a 1 (SNZ-111).</summary>
    public float RunWeight => _weights[RunStep];

    /// <summary>A che punto è il passo, da 0 a 1; a ritroso camminando all'indietro.</summary>
    public float Phase { get; private set; }

    /// <summary>Di quanto sono girate le gambe rispetto alla mira, in radianti, positivo a sinistra.</summary>
    public float LegTurn { get; private set; }

    /// <summary>Di quanto stanno girati bacino e gambe, in radianti e positivo a sinistra, anche da fermo: chi tira con l'arco sta di fianco (SNZ-20). I passi seguono comunque la direzione in cui va. <c>null</c>: come sempre.</summary>
    public float? Stance { get; set; }

    /// <summary>Quanti metri si fanno in un ciclo di <c>walk</c>, <c>walk_left</c>, <c>walk_right</c>, <c>run</c> e <c>crouch_walk</c>: in avanti (X) e a sinistra (Y).</summary>
    public IReadOnlyList<Vector2> Strides => _strides;

    /// <summary>A quanti metri al secondo cammina questo personaggio (SNZ-111): ognuno può avere le sue velocità.</summary>
    public float WalkSpeed { get; set; }

    /// <summary>E a quanti corre. Se non è più di <see cref="WalkSpeed"/> non corre mai.</summary>
    public float RunSpeed { get; set; }

    /// <summary>Quanto una velocità è di corsa per lui: 0 quella a cui cammina, 1 quella a cui corre.</summary>
    public float RunShareOf(float speed) => RunSpeed > WalkSpeed ? (speed - WalkSpeed) / (RunSpeed - WalkSpeed) : 0f;

    /// <summary>Il punto della suola che ha appena toccato terra, in metri del modello, o <c>null</c> se in questo passo nessun piede è arrivato (SNZ-111).</summary>
    public Vector3? Landed { get; private set; }

    /// <param name="rig">Lo scheletro del personaggio.</param>
    /// <param name="clips">Le animazioni, con le ossa nell'ordine di <paramref name="rig"/>.</param>
    /// <param name="vertices">I vertici della mesh a riposo, per trovare le suole.</param>
    /// <param name="bones">Le 4 ossa di ogni vertice.</param>
    /// <param name="weights">I 4 pesi di ogni vertice.</param>
    /// <param name="scale">La scala a cui il modello si vede.</param>
    /// <param name="settings">Le regolazioni.</param>
    /// <returns>Gli errori nominano ogni animazione e ogni osso che manca, e le camminate che non portano da nessuna parte.</returns>
    public static Result<CharacterMotion> Create(
        PoseRig rig, IEnumerable<PoseClip> clips, IReadOnlyList<Vector3> vertices, IReadOnlyList<int> bones, IReadOnlyList<float> weights, float scale, MotionSettings settings)
    {
        ArgumentNullException.ThrowIfNull(rig);
        ArgumentNullException.ThrowIfNull(clips);
        ArgumentNullException.ThrowIfNull(settings);
        var byName = clips.ToDictionary(clip => clip.Name, StringComparer.Ordinal);
        List<Error> missing =
        [
            .. new[] { Idle, Walk, WalkLeft, WalkRight, Attack, Guard, JabRight, JabLeft, Death }.Where(name => !byName.ContainsKey(name))
                .Select(name => new Error("animation_missing", $"manca l'animazione {name}")),
            .. new[] { "pelvis", "torso", "head", "thigh_l", "thigh_r", "foot_l", "foot_r" }.Where(name => rig.Find(name) < 0)
                .Select(name => new Error("bone_missing", $"manca l'osso {name}")),
        ];
        if (missing.Count > 0)
        {
            return Result<CharacterMotion>.Failure(missing);
        }

        var soles = new Soles(rig, vertices, bones, weights);
        List<Error> still = [.. byName.Values.Select(clip => (clip.Name, Problem: soles.Problem(clip))).Where(clip => clip.Problem is not null)
            .Select(clip => new Error("animation_still", $"{clip.Name}: {clip.Problem}"))];
        return still.Count > 0
            ? Result<CharacterMotion>.Failure(still)
            : Result<CharacterMotion>.Success(new CharacterMotion(rig, byName, soles, scale, settings));
    }

    /// <summary>
    /// Parte un colpo. Con un'arma (<see cref="IsArmed"/>) sono tre in fila, o quello che la estrae se è ancora nel fodero; a mani nude è un pugno, destro
    /// e poi sinistro a turno finché non si fa una pausa. Da fermi lo fa tutto il corpo, e camminando le gambe continuano.
    /// </summary>
    public void PlayAttack() => _hits.Play(IsArmed, _draw.IsMainStowed);

    /// <summary>
    /// Un gesto del lavoro a mano (SNZ-276): la clip <paramref name="clip"/> della Fucina riparte dall'inizio e si ferma sull'ultima posa, una
    /// volta anche se è in ciclo (SNZ-377); busto e
    /// braccia la fanno, le gambe restano quelle del passo. Una clip che non c'è non cambia niente.
    /// </summary>
    public void PlayForge(string clip) => _forge.Play(clip);

    /// <summary>
    /// Lo strumento in mano, fermo (SNZ-377): la clip <paramref name="clip"/> della Fucina o del Laboratorio sul suo primo fotogramma, finché un
    /// gesto (<see cref="PlayForge"/>) non la fa partire. Una clip che non c'è non cambia niente.
    /// </summary>
    public void HoldForge(string clip) => _forge.Hold(clip);

    /// <summary>Vero se non c'è un gesto del lavoro a mano in corso (finito, tenuto fermo o nessuno).</summary>
    public bool IsForgeDone => _forge.IsDone;

    /// <summary>
    /// Un gesto del lavoro a mano sopra quello che c'è (SNZ-284): la clip <paramref name="clip"/> muove una volta solo le ossa che ha (il soffietto
    /// della sinistra mentre la destra mescola). Una clip che non c'è non cambia niente.
    /// </summary>
    public void PlayForgeOver(string clip) => _forge.PlayOver(clip);

    /// <summary>La clip del lavoro a mano che si vede sopra l'altra (<see cref="PlayForgeOver"/>); <c>null</c> se non c'è.</summary>
    public string? ForgeOver => _forge.Over;

    /// <summary>Smesso il lavoro a mano: la posa della Fucina esce sfumando.</summary>
    public void StopForge() => _forge.Stop();

    /// <summary>
    /// Parte il gesto di un'abilità (SNZ-299): l'animazione <paramref name="gesture"/>, con l'arma, se il corpo la ha; se no il colpo di sempre
    /// (<see cref="PlayAttack"/>).
    /// </summary>
    public void PlayGesture(string gesture)
    {
        if (_clips.TryGetValue(gesture, out var clip))
        {
            _hits.PlayGesture(clip);
        }
        else
        {
            PlayAttack();
        }
    }

    /// <summary>Se il corpo ha l'animazione <paramref name="name"/>.</summary>
    public bool Has(string name) => _clips.ContainsKey(name);

    /// <summary>Il colpo con l'arma è andato a segno: la posa di chi colpisce si ferma per <paramref name="seconds"/> secondi, le gambe no.</summary>
    public void HoldHit(float seconds) => _hits.Hold(seconds);

    /// <summary>
    /// Da ora porta queste armi, o nessuna. Se le ha già in mano (<see cref="IsWeaponDrawn"/>) non fa il gesto.
    /// </summary>
    /// <param name="gesture">L'animazione con cui le estrae; una che non c'è non dà nessun gesto, e le armi passano di mano lo stesso.</param>
    /// <param name="seconds">Quanto dura il gesto.</param>
    /// <param name="gripShare">A che punto del gesto la mano è sull'arma.</param>
    /// <param name="clearShare">A che punto l'arma è uscita dal suo posto.</param>
    /// <param name="strikesWithIt">Se colpisce con l'arma: se no, per colpire la ripone.</param>
    /// <param name="weapons">Le armi.</param>
    public void CarryWeapon(string? gesture, float seconds, float gripShare, float clearShare, bool strikesWithIt, IReadOnlyList<CarriedWeapon> weapons) =>
        _draw.Carry(gesture is null ? null : _clips.GetValueOrDefault(gesture), seconds, gripShare, clearShare, strikesWithIt, weapons);

    /// <summary>
    /// Dov'è adesso l'arma <paramref name="index"/>: se la porta la mano o sta ancora al suo posto, la sua posa rispetto all'osso che la porta o a ciò a cui è
    /// appesa, e quanto questo è girato.
    /// </summary>
    public (bool IsOnHand, ModelPose Local, Quaternion Lean) WeaponAt(int index) => _draw.WeaponAt(index);

    /// <summary>La stessa arma, nello spazio del modello.</summary>
    public ModelPose WeaponInModel(int index) => _draw.WeaponInModel(index, _posed);

    /// <summary>Lo scudo ha parato un colpo (SNZ-190): cede e torna in guardia. A scudo giù non fa niente.</summary>
    public void PlayBlock() => _shield.PlayBlock();

    /// <summary>La parata perfetta (SNZ-190): lo scudo spinge avanti e torna in guardia. A scudo giù non fa niente.</summary>
    public void PlayParry() => _shield.PlayParry();

    /// <summary>Si stacca da terra adesso, con un salto (SNZ-118); chi è per aria senza averlo detto cade.</summary>
    public void PlayJump() => _air.Jump();

    /// <summary>È già morto quando compare: al prossimo passo è a terra, nella posa in cui la caduta finisce, senza cadere.</summary>
    public void LieDown() => LieDown(isDown: false);

    /// <summary>Come <see cref="LieDown()"/>, KO (SNZ-203) se <paramref name="isDown"/>, se no morto.</summary>
    public void LieDown(bool isDown)
    {
        (IsDead, IsDown, _wasDown) = (!isDown, isDown, isDown);
        (_deathTime, _dying, _riseTime) = (Math.Max(_death.Length, _koFall?.Length ?? 0f), 1f, -1f);
    }

    /// <summary>Un passo di tempo: <paramref name="forward"/> e <paramref name="left"/> sono la velocità rispetto a dove guarda il corpo.</summary>
    public void Step(float seconds, float forward, float left)
    {
        var velocity = IsDead ? Vector2.Zero : new Vector2(forward, left);

        // Rialzato da KO si alza con la sua clip, e fino alla fine conta come a terra; una nuova caduta comincia dall'inizio.
        if (_wasDown != IsDown)
        {
            _riseTime = !IsDown && !IsDead && _koRise is not null ? 0f : -1f;
            _deathTime = IsDown ? 0f : _deathTime;
        }

        _wasDown = IsDown;
        _riseTime = _riseTime < 0f || IsDown || IsDead || _riseTime + seconds >= _koRise!.Length ? -1f : _riseTime + seconds;
        var isRising = _riseTime >= 0f;
        var lies = IsDead || IsDown || isRising;
        var low = IsLow ? 1f : 0f;
        _lowTime = _started ? Math.Clamp(_lowTime + ((IsLow ? seconds : -seconds) / _settings.CrouchSeconds), 0f, 1f) : low;
        var isSliding = IsSliding && !lies;
        _slideTime = isSliding ? (_slideLinear > 0f && _wasSliding ? _slideTime + seconds : 0f) : _slideTime;
        _slideLinear = _started ? Math.Clamp(_slideLinear + (isSliding ? seconds / _settings.SlideInSeconds : -seconds / _settings.SlideOutSeconds), 0f, 1f) : isSliding ? 1f : 0f;
        _wasSliding = isSliding;

        // Prima delle gambe: ciò che conta è com'erano le cosce allo stacco.
        var ahead = _reversed || RunSpeed <= 0f ? 0f : Math.Clamp(velocity.Length() / RunSpeed, 0f, 1f);
        var isRightAhead = _rotations[_thighs[1]].X > _rotations[_thighs[0]].X;
        _air.Step(seconds, IsAirborne && !lies, VerticalSpeed, TakeOffSpeed, FlightSeconds, ahead, isRightAhead, SlideWeight, !_started);
        StepLegs(seconds, velocity);
        _dash.Step(seconds, IsDashing && !lies, _backward, isRightAhead, SlideWeight, !_started);
        _started = true;
        _idleTime = (_idleTime + seconds) % _idle.Length;
        _crouchTime = (_crouchTime + seconds) % _crouchIdle.Length;
        _hits.Step(seconds);
        _draw.Step(seconds, IsWeaponDrawn, IsAttacking, _hits.Drawing, isSliding || IsDashing, IsDead);
        _shield.Step(seconds, IsGuarding && !lies);
        _map.Step(seconds, IsHoldingMap && !lies);
        // SNZ-377: chi si mette a camminare ha le braccia del passo, anche visto da un altro PC (dove il minigioco non c'è e la velocità
        // viene dalle posizioni): la posa del lavoro esce sfumando, e la riporta il primo gesto alla postazione. Conta il momento in cui
        // parte: arrivando, mentre il passo rallenta, la posa della postazione resta.
        var walking = velocity.Length() > Math.Max(2f * StillSpeed, WalkSpeed / 4f);
        if (walking && !_wasWalking)
        {
            _forge.Stop();
        }

        _wasWalking = walking;

        _forge.Step(seconds, !lies);
        _deathTime = lies ? _deathTime + seconds : _dying > 0f ? _deathTime : 0f;
        _dying = Math.Clamp(_dying + ((lies ? seconds : -seconds) / _settings.BlendSeconds), 0f, 1f);
        var crawls = IsDown && _koCrawl is not null && velocity.Length() >= StillSpeed / 4f;
        _crawling = Math.Clamp(_crawling + ((crawls ? seconds : -seconds) / _settings.BlendSeconds), 0f, 1f);
        _crawlTime = IsDown && _koCrawl is not null ? (_crawlTime + (velocity.Length() * seconds / _crawlStride * _koCrawl.Length)) % _koCrawl.Length : 0f;
        var revives = IsReviving && !lies && _revive is not null;
        _reviving = Math.Clamp(_reviving + ((revives ? seconds : -seconds) / _settings.BlendSeconds), 0f, 1f);
        _reviveTime = _reviving > 0f ? (_reviveTime + seconds) % _revive!.Length : 0f;

        BlendClips();
        TurnTowardsTheWay();
        Fall(isRising);
        Kneel();
        StandOnTheSoles();
        LieOnTheSlope(seconds);
        _draw.Place(_rotations, _positions, _posed, (1f - SlideWeight) * (1f - DashWeight) * (1f - _dying));
    }

    private void StepLegs(float seconds, Vector2 velocity)
    {
        var speed = velocity.Length();
        var isMoving = speed > StillSpeed;

        // Da accovacciati si fanno solo passi in avanti o a ritroso, a ogni velocità: le gambe si girano sempre del tutto.
        var low = LowWeight;
        var share = Math.Max(low, Math.Clamp((speed - _settings.TurnFromSpeed) / (_settings.TurnFullSpeed - _settings.TurnFromSpeed), 0f, 1f));
        share = Stance is null ? share : low;
        Span<float> wanted = [0f, 0f, 0f, 0f, 0f];
        var turn = 0f;
        if (isMoving)
        {
            turn = share * WantedTurn(velocity);
        }

        turn = Stance ?? turn;

        if (_wasSliding && isMoving)
        {
            // Si scivola coi piedi avanti, da qualunque parte si guardi: anche all'indietro, e per la via più corta.
            turn = LegTurn + MathF.IEEERemainder(MathF.Atan2(velocity.Y, velocity.X) - LegTurn, MathF.Tau);
        }

        LegTurn = float.Lerp(LegTurn, turn, Ease(seconds, IsDashing ? _settings.DashInSeconds : _settings.TurnSeconds));
        LegTurn = MathF.IEEERemainder(LegTurn, MathF.Tau);

        // Ciò che resta da fare alle animazioni, visto dalle gambe.
        var (sin, cos) = MathF.SinCos(LegTurn);
        var way = new Vector2((velocity.X * cos) + (velocity.Y * sin), (velocity.Y * cos) - (velocity.X * sin));
        if (isMoving)
        {
            _reversed = _reversed ? way.X < ReverseMargin * speed : way.X < -ReverseMargin * speed;

            // Di corsa solo in avanti: andando a ritroso, anche per l'attimo in cui si rallenta, si cammina.
            _running = !_reversed && RunSpeed > WalkSpeed && RunShareOf(speed) > (_running ? _settings.WalkBelowShare : _settings.RunAboveShare);
            var aheadClip = _running ? RunStep : 0;

            // Da TurnFullSpeed in su le gambe si girano del tutto, e finché non arrivano si fanno già i passi in avanti. I passi
            // di lato sono corti: anche una piccola differenza di direzione ne chiederebbe tanti, e mischiandoli alla falcata
            // il corpo saltella e cambia ritmo a ogni cambio di direzione (SNZ-111).
            way = new Vector2(float.Lerp(way.X, _reversed ? -speed : speed, share), way.Y * (1f - share));
            var ahead = Math.Max(0f, _reversed ? -way.X : way.X) / _strides[aheadClip].X;
            var isLeftClip = way.Y > 0f != _reversed;
            var aside = MathF.Abs(way.Y) / MathF.Abs(_strides[isLeftClip ? 1 : 2].Y);
            var cycles = ahead + aside;
            var size = Math.Min(1f, cycles * _steps[0].Length / _settings.MinPace);
            wanted[aheadClip] = (1f - low) * size * ahead / cycles;
            wanted[isLeftClip ? 1 : 2] = (1f - low) * size * aside / cycles;
            wanted[CrouchStep] = low * Math.Min(1f, MathF.Abs(way.X) / _strides[CrouchStep].X * _steps[0].Length / _settings.MinPace);
        }
        else
        {
            _reversed = _backward = _running = false;
        }

        var ease = Ease(seconds, _settings.BlendSeconds);
        var stride = Vector2.Zero;
        for (var clip = 0; clip < _weights.Length; clip++)
        {
            _weights[clip] = float.Lerp(_weights[clip], wanted[clip], ease);
            stride += _strides[clip] * _weights[clip];
        }

        // In aria i piedi non spingono: il passo riprende da dov'era. A terra, il ritmo che fa scorrere il piede a terra all'indietro quanto il corpo va avanti; negativo all'indietro.
        if (isMoving && !IsAirborne && stride.LengthSquared() > 1e-6f)
        {
            var pace = Vector2.Dot(way, stride) / stride.LengthSquared() * _steps[0].Length;
            Phase += Math.Clamp(pace, -_settings.MaxPace, _settings.MaxPace) / _steps[0].Length * seconds;
            Phase -= MathF.Floor(Phase);
        }
    }

    // Verso dove si va, o verso il contrario se si va indietro: così il giro non passa mai di molto i 90°.
    private float WantedTurn(Vector2 velocity)
    {
        var way = MathF.Atan2(velocity.Y, velocity.X);
        _backward = MathF.Abs(way) > float.DegreesToRadians(_backward ? ForwardFrom : BackwardFrom);
        return _backward ? way - MathF.CopySign(MathF.PI, way) : way;
    }

    private void BlendClips()
    {
        var (still, low) = (1f - StepWeight, LowWeight);
        // Prima si alzano le cosce e poi si tendono le ginocchia: insieme, il piede finirebbe nel pavimento e il corpo farebbe un saltello.
        // Chi salta da una scivolata è subito in volo: il corpo non resta a terra.
        var flight = AirWeight;
        var slide = SlideWeight * (1f - flight);
        var slideOfThighs = 1f - ((1f - _slideLinear) * (1f - _slideLinear));
        slideOfThighs *= 1f - flight;
        var slideTime = SlideSeconds > 0f ? _slideTime * _slide.Length / SlideSeconds : _slideTime;
        slideTime = _slide.Loops ? slideTime % _slide.Length : Math.Min(slideTime, _slide.Length);
        var dash = DashWeight;
        var (hit, hitOfLegs) = (_hits.Weight, _hits.Weight * HitOfLegs * still);
        for (var bone = 0; bone < _rotations.Length; bone++)
        {
            var rotation = Scaled(_idle.Rotation(bone, _idleTime), still * (1f - low));
            var position = (_idle.Position(bone, _idleTime) ?? Vector3.Zero) * still * (1f - low);
            if (low > 0f)
            {
                rotation += Scaled(_crouchIdle.Rotation(bone, _crouchTime), still * low);
                position += (_crouchIdle.Position(bone, _crouchTime) ?? Vector3.Zero) * still * low;
            }

            for (var clip = 0; clip < _steps.Length; clip++)
            {
                var time = Phase * _steps[clip].Length;
                rotation += Scaled(_steps[clip].Rotation(bone, time), _weights[clip]);
                position += (_steps[clip].Position(bone, time) ?? Vector3.Zero) * _weights[clip];
            }

            // Il bacino ha un conto suo, in TurnTowardsTheWay. Da bassi la testa resta alta come prima del colpo: il busto è piegato.
            (rotation, position) = _air.Pose(bone, Quaternion.Normalize(rotation), position);
            rotation = _forge.Pose(bone, _map.Pose(bone, _shield.Pose(bone, _draw.Pose(bone, rotation))));
            position = bone == _pelvis ? position : Vector3.Lerp(_forge.Shift(bone, _map.Shift(bone, _shield.Shift(bone, _draw.Shift(bone, position)))), _hits.Positions[bone], hit);
            var weight = bone == _pelvis ? 0f : _isOfLegs[bone] ? hitOfLegs : bone == _head ? hit * (1f - low) : hit;
            _rotations[bone] = _draw.PoseOfLeft(bone, weight > 0f ? _shield.PoseOfShield(bone, Quaternion.Slerp(rotation, _hits.Rotations[bone], weight)) : rotation);
            _positions[bone] = position;
            if (slide > 0f)
            {
                _rotations[bone] = Quaternion.Slerp(_rotations[bone], _slide.Rotation(bone, slideTime) ?? Quaternion.Identity, bone == _thighs[0] || bone == _thighs[1] ? slideOfThighs : slide);
                _positions[bone] = Vector3.Lerp(position, _slide.Position(bone, slideTime) ?? Vector3.Zero, slide);
            }

            if (dash > 0f)
            {
                var (turn, shift) = _dash.Pose(bone, DashSeconds);
                _rotations[bone] = Quaternion.Slerp(_rotations[bone], turn, dash);
                _positions[bone] = Vector3.Lerp(_positions[bone], shift, dash);
            }
        }
    }

    // Da bassi, e in volo, un pugno lo fanno busto, testa e braccia: le gambe restano come sono.
    private float HitOfLegs => _hits.OfLegs * (1f - LowWeight) * (1f - SlideWeight) * (1f - AirWeight) * (1f - DashWeight);

    // Le gambe verso il cammino: quasi tutto il giro lo fa il bacino, le cosce ciò che manca. Busto e testa disfano il
    // giro del bacino, il busto quanto può e la testa il resto. Anche un pugno gira il bacino: da fermi quanto dice
    // l'animazione, coi piedi che lo seguono; camminando una parte sola, e le cosce la disfano.
    private void TurnTowardsTheWay()
    {
        var most = float.DegreesToRadians(_settings.PelvisMaxDegrees);
        var ofPelvis = Math.Clamp(LegTurn * _settings.PelvisShare, -most, most);
        var ofLegs = _hits.Weight * HitOfLegs;
        var standing = ofLegs * (1f - StepWeight);
        var hit = _hits.Rotations[_pelvis];
        var steps = _rotations[_pelvis];

        // Dove guarderebbero busto e testa senza il giro delle gambe: è lì che devono restare.
        var torso = Quaternion.Slerp(steps, hit, ofLegs) * _rotations[_torso];
        var head = torso * _rotations[_head];

        // Scattando il busto guarda ancora la mira, ma pende verso dove si va.
        var lean = Around(LegTurn * DashWeight);
        (torso, head) = (lean * torso * Quaternion.Conjugate(lean), lean * head * Quaternion.Conjugate(lean));

        var legs = Around(LegTurn) * Quaternion.Slerp(steps, hit, standing);
        var turned = Around(ofPelvis + (YawOf(hit) * _settings.JabPelvisShare * (ofLegs - standing))) * Quaternion.Slerp(steps, hit, standing);
        _rotations[_pelvis] = turned;
        _positions[_pelvis] = Vector3.Lerp(Vector3.Transform(_positions[_pelvis], Around(LegTurn)), _hits.Positions[_pelvis], standing);
        _rotations[_torso] = Limited(_torso, Quaternion.Conjugate(turned) * torso);
        _rotations[_head] = Limited(_head, Quaternion.Conjugate(turned * _rotations[_torso]) * head);
        foreach (var thigh in _thighs)
        {
            _rotations[thigh] = Limited(thigh, Quaternion.Conjugate(turned) * legs * _rotations[thigh]);
        }
    }

    // A terra: la morte, o il KO con le sue clip (la caduta, poi fermo o strisciando, e il rialzarsi).
    private void Fall(bool isRising)
    {
        if (_dying <= 0f)
        {
            return;
        }

        var ko = (IsDown || isRising) && _koFall is not null && _koIdle is not null;
        for (var bone = 0; bone < _rotations.Length; bone++)
        {
            var (rotation, position) = ko ? DownPose(bone, isRising) : (_death.Rotation(bone, Math.Min(_deathTime, _death.Length)), _death.Position(bone, Math.Min(_deathTime, _death.Length)));
            _rotations[bone] = Quaternion.Slerp(_rotations[bone], rotation ?? Quaternion.Identity, _dying);
            _positions[bone] = Vector3.Lerp(_positions[bone], position ?? Vector3.Zero, _dying);
        }
    }

    private (Quaternion?, Vector3?) DownPose(int bone, bool isRising)
    {
        if (isRising)
        {
            return (_koRise!.Rotation(bone, _riseTime), _koRise.Position(bone, _riseTime));
        }

        if (_deathTime < _koFall!.Length)
        {
            return (_koFall.Rotation(bone, _deathTime), _koFall.Position(bone, _deathTime));
        }

        var idleTime = (_deathTime - _koFall.Length) % _koIdle!.Length;
        var (rotation, position) = (_koIdle.Rotation(bone, idleTime) ?? Quaternion.Identity, _koIdle.Position(bone, idleTime) ?? Vector3.Zero);
        if (_crawling > 0f && _koCrawl is not null)
        {
            rotation = Quaternion.Slerp(rotation, _koCrawl.Rotation(bone, _crawlTime) ?? Quaternion.Identity, _crawling);
            position = Vector3.Lerp(position, _koCrawl.Position(bone, _crawlTime) ?? Vector3.Zero, _crawling);
        }

        return (rotation, position);
    }

    // Chi rianima s'inginocchia sul compagno (revive), sopra il resto.
    private void Kneel()
    {
        if (_reviving <= 0f)
        {
            return;
        }

        for (var bone = 0; bone < _rotations.Length; bone++)
        {
            _rotations[bone] = Quaternion.Slerp(_rotations[bone], _revive!.Rotation(bone, _reviveTime) ?? Quaternion.Identity, _reviving);
            _positions[bone] = Vector3.Lerp(_positions[bone], _revive.Position(bone, _reviveTime) ?? Vector3.Zero, _reviving);
        }
    }

    // Mischiando le pose la gamba d'appoggio può finire sotto il pavimento: si alza il corpo sul punto più basso.
    private void StandOnTheSoles()
    {
        var lift = -Math.Min(0f, _soles.Lowest(_rotations, _positions));
        _positions[_pelvis].Y += lift;
        Landed = null;
        for (var foot = 0; foot < _onGround.Length; foot++)
        {
            // Per staccarsi bisogna alzarsi del doppio: a filo della soglia non si appoggia due volte.
            var point = _soles.LowestPoints[foot] + (Vector3.UnitY * lift);
            var isDown = point.Y < Soles.ContactHeight * (_onGround[foot] ? 2f : 1f);
            Landed = isDown && !_onGround[foot] && !IsAirborne ? point : Landed;
            _onGround[foot] = isDown;
        }
    }

    // Scivolando su una scala il corpo è disteso lungo la discesa: tutto gira attorno ai piedi, dalla parte dove si va.
    private void LieOnTheSlope(float seconds)
    {
        var incline = Math.Clamp(Incline, -MostIncline, MostIncline) * SlideWeight * (1f - _dying);
        _incline = float.Lerp(_incline, incline, Ease(seconds, _settings.BlendSeconds));
        if (MathF.Abs(_incline) < 0.001f)
        {
            return;
        }

        var rest = _rig.Rests[_pelvis].Position;
        var tilt = Quaternion.CreateFromAxisAngle(Vector3.Transform(Vector3.UnitX, Around(LegTurn)), _incline);
        _positions[_pelvis] = Vector3.Transform(rest + _positions[_pelvis], tilt) - rest;
        _rotations[_pelvis] = tilt * _rotations[_pelvis];
    }

    private Quaternion Limited(int bone, Quaternion rotation) => BendLimits.Clamp(rotation, BendLimits.Of(_rig.Names[bone]));

    private static float YawOf(Quaternion rotation) => 2f * MathF.Atan2(rotation.Y, rotation.W);

    private static Quaternion Around(float yaw) => Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);

    private static float Ease(float seconds, float time) => 1f - MathF.Exp(-seconds / time);

    // Entro i limiti di piega ogni rotazione sta nella stessa metà della sfera (W positivo), quindi si possono sommare.
    private static Quaternion Scaled(Quaternion? rotation, float weight)
    {
        var value = rotation ?? Quaternion.Identity;
        return value * (value.W < 0f ? -weight : weight);
    }
}
