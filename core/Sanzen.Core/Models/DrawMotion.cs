using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Il gesto di estrarre e di riporre le armi, sopra la posa di chi sta fermo, cammina, corre o è in volo (<see cref="CharacterMotion"/>): solo
/// busto e braccia, mentre la testa resta alla mira. È un'animazione sola, e riporre è la stessa all'indietro. Ogni braccio va per conto suo
/// (<see cref="WeaponSide"/>): estraendo con un colpo la spada esce tagliando, e lo scudo arriva dopo. L'arma prima scorre fuori dal suo posto e poi
/// segue la mano; finché scorre è la mano che sta su di lei (<see cref="ArmReach"/>), comunque siano messi busto e bacino.
/// </summary>
internal sealed class DrawMotion
{
    /// <summary>Nel fendente d'estrazione (<c>attack_draw</c>), quando la mano è sull'elsa, quando la lama è fuori e quando segue la mano, in secondi: gli istanti disegnati da <c>genera_spada.py</c>.</summary>
    private static readonly float[] StrikeSeconds = [2f / 30f, 4f / 30f, 6f / 30f];

    // Da quando, nel fendente d'estrazione, l'altro braccio va a prendere la sua.
    private const float OtherArmSeconds = 0.27f;

    // Quanto ci mette tutta la strada quando il gesto non si può fare: un colpo, uno scatto, la morte. Svelta, ma mai un salto.
    private const float HurrySeconds = 0.25f;

    // Per quanto chi è morto tiene l'arma dov'era prima di crederla dove dice chi decide: una pedina fa il gesto in ritardo, e può essere
    // morta da un'altra parte del gesto. Meno, e cambierebbe posto due volte aspettando lo stato in viaggio.
    private const float DeadLagSeconds = 0.5f;

    private readonly PoseRig _rig;
    private readonly bool[] _isOfRight;
    private readonly bool[] _isOfLeft;
    private readonly int _torso;
    private readonly int _head;
    private readonly WeaponSide _right = new();
    private readonly WeaponSide _left = new();
    private readonly ArmReach _arm;
    private Carried[] _weapons = [];
    private PoseClip? _clip;
    private float _seconds;
    private bool _strikesWithIt;
    private bool _isSettled;
    private bool _isPunching;
    private bool _wasDead;
    private float _disagrees;

    public DrawMotion(PoseRig rig)
    {
        _rig = rig;
        (_torso, _head) = (rig.Find("torso"), rig.Find("head"));
        _isOfRight = [.. rig.Names.Select(name => name is "upper_arm_r" or "forearm_r" or "hand_r")];
        _isOfLeft = [.. rig.Names.Select(name => name is "upper_arm_l" or "forearm_l" or "hand_l")];
        _arm = new ArmReach(rig);
    }

    /// <summary>Vero se l'arma è in mano, o ci sta arrivando; falso se è riposta. Di chi ne ha due dice quella con cui colpisce.</summary>
    public bool IsInHand => Main.IsInHand;

    /// <summary>Vero se l'arma con cui si colpisce non è ancora fuori dal suo posto: il colpo comincia estraendola.</summary>
    public bool IsMainStowed => _strikesWithIt && !_right.IsClear;

    /// <summary>Quanto conta il gesto, da 0 a 1.</summary>
    public float Weight => Math.Max(_right.Weight, _left.Weight);

    /// <summary>Vero se ha un'arma e colpisce con quella.</summary>
    public bool StrikesWithIt => _strikesWithIt && _weapons.Length > 0;

    public int Count => _weapons.Length;

    private WeaponSide Main => _strikesWithIt ? _right : _left;

    /// <summary>Le armi sono altre, o non ce ne sono: col loro gesto, e senza farlo adesso.</summary>
    public void Carry(PoseClip? clip, float seconds, float gripShare, float clearShare, bool strikesWithIt, IReadOnlyList<CarriedWeapon> weapons)
    {
        (_clip, _seconds, _strikesWithIt, _isSettled, _wasDead) = (clip, seconds, strikesWithIt, false, false);
        foreach (var side in (WeaponSide[])[_right, _left])
        {
            (side.GripShare, side.ClearShare) = (gripShare, clearShare);
            side.Forget();
        }

        _weapons = [.. weapons.Where(weapon => _rig.Find(weapon.HandBone) >= 0 && _rig.Find(weapon.StowBone) >= 0).Select(weapon => new Carried(weapon, _rig, weapon.HandBone.EndsWith('r') ? _right : _left))];
    }

    /// <param name="seconds">Quanto dura il passo.</param>
    /// <param name="isDrawn">Se le armi vanno in mano.</param>
    /// <param name="isHitting">Se c'è un colpo in corso.</param>
    /// <param name="drawStrike">Da quanto dura il fendente d'estrazione, o <c>null</c> se il colpo non è quello.</param>
    /// <param name="isRushing">Se scatta o scivola: le braccia servono a quello.</param>
    /// <param name="isDead">Se è morto.</param>
    public void Step(float seconds, bool isDrawn, bool isHitting, float? drawStrike, bool isRushing, bool isDead)
    {
        _isPunching = isHitting && !_strikesWithIt;
        if (isDead)
        {
            // Chi muore a metà del gesto ha l'arma da una parte o dall'altra; tornato in vita è com'è, senza gesto.
            var isKnown = _isSettled || _wasDead;
            var isInHand = isKnown ? IsInHand : isDrawn;
            _disagrees = isInHand == isDrawn ? 0f : _disagrees + seconds;
            Both(_disagrees < DeadLagSeconds ? isInHand : isDrawn, seconds, isKnown ? HurrySeconds : 0f);
            _isSettled = false;
        }
        else if (!_isSettled)
        {
            Both(isDrawn || (isHitting && _strikesWithIt && drawStrike is null), seconds, 0f);
            _isSettled = true;
        }
        else if (isHitting && !_strikesWithIt)
        {
            // Per un pugno l'arma torna in fretta al suo posto; se va in mano resta lì: il colpo della pedina di chi tira è il tiro (SNZ-358).
            Both(isDrawn, seconds, HurrySeconds);
        }
        else if (isHitting)
        {
            // Il colpo non aspetta: la spada esce col taglio, o se è già fuori arriva in mano. Lo scudo fa il suo gesto, e dopo.
            if (drawStrike is { } time)
            {
                _right.Progress = Math.Max(_right.Progress, At(time));
            }
            else
            {
                _right.Go(true, seconds, HurrySeconds);
            }

            if (drawStrike is not < OtherArmSeconds)
            {
                _left.Go(true, seconds, _seconds);
            }
        }
        else if (isRushing)
        {
            Rush(_right, seconds);
            Rush(_left, seconds);
        }
        else
        {
            Both(isDrawn, seconds, _seconds);
        }

        _disagrees = isDead ? _disagrees : 0f;
        _wasDead = isDead;
        var canGesture = _clip is not null && !isDead && (!isHitting || _strikesWithIt);
        _right.Settle(canGesture && !isHitting, seconds);
        _left.Settle(canGesture, seconds);
    }

    /// <summary>La posa dell'osso <paramref name="bone"/> col gesto sopra <paramref name="rotation"/>, prima che un colpo lo prenda.</summary>
    public Quaternion Pose(int bone, Quaternion rotation)
    {
        if (_isOfRight[bone])
        {
            return OfArm(_right, bone, rotation);
        }

        if (bone != _torso && bone != _head)
        {
            return rotation;
        }

        // Il busto si gira in più di com'è, e la testa lo disfa.
        var side = _left.Weight > _right.Weight ? _left : _right;
        if (side.Weight <= 0f || _clip is null)
        {
            return rotation;
        }

        var turn = Quaternion.Slerp(Quaternion.Identity, _clip.Rotation(_torso, side.Shown * _clip.Length) ?? Quaternion.Identity, side.Weight);
        return bone == _torso ? rotation * turn : Quaternion.Conjugate(turn) * rotation;
    }

    /// <summary>E il braccio sinistro, sopra un colpo: lo scudo si prende anche mentre la destra colpisce.</summary>
    public Quaternion PoseOfLeft(int bone, Quaternion rotation) => _isOfLeft[bone] ? OfArm(_left, bone, rotation) : rotation;

    /// <summary>Lo spostamento dell'osso, la spalla che rientra verso ciò che la mano prende.</summary>
    public Vector3 Shift(int bone, Vector3 position)
    {
        var side = _isOfRight[bone] ? _right : _isOfLeft[bone] ? _left : null;
        return side is { Weight: > 0f } && _clip?.Position(bone, side.Shown * _clip.Length) is { } wanted ? Vector3.Lerp(position, wanted, side.Weight) : position;
    }

    /// <summary>
    /// Porta le mani sulle armi che stanno uscendo dal loro posto, e mette ogni arma dove va. <paramref name="posed"/> sono le pose delle ossa, che qui cambiano con le braccia.
    /// </summary>
    /// <param name="rotations">Gli scarti dal riposo, da cambiare.</param>
    /// <param name="positions">Gli spostamenti.</param>
    /// <param name="posed">Dove scrivere le pose delle ossa.</param>
    /// <param name="free">Quanto le braccia sono libere di farlo, da 0 a 1: chi scatta, scivola o cade le usa per altro.</param>
    public void Place(Quaternion[] rotations, Vector3[] positions, ModelPose[] posed, float free)
    {
        if (_weapons.Length == 0)
        {
            return;
        }

        _rig.Pose(rotations, positions, posed);
        foreach (var weapon in _weapons)
        {
            var side = weapon.Side;
            weapon.Lean = Quaternion.Slerp(Quaternion.Identity, weapon.Spec.Lean, side.Lean);
            var stowed = weapon.Spec.Stowed with { Position = weapon.Spec.Stowed.Position + (weapon.Spec.Way * side.Out) };
            weapon.IsOnHand = side.IsClear;
            if (side.Progress <= 0f)
            {
                weapon.Local = weapon.Spec.Stowed;
                continue;
            }

            var hanger = posed[weapon.Stow].Compose(weapon.Spec.Hanger with { Rotation = weapon.Spec.Hanger.Rotation * weapon.Lean });
            var there = hanger.Compose(stowed);
            if (weapon.IsHeldByFist && !_isPunching && side.Hold * free > 0f)
            {
                _arm.Reach(weapon.Hand, weapon.Spec.InHand, there, side.Hold * free, rotations, positions, posed);
            }

            if (!side.IsClear)
            {
                weapon.Local = stowed;
                continue;
            }

            var fromHand = posed[weapon.Hand].Inverse().Compose(there);
            weapon.Local = new ModelPose(Quaternion.Slerp(fromHand.Rotation, weapon.Spec.InHand.Rotation, side.Caught), Vector3.Lerp(fromHand.Position, weapon.Spec.InHand.Position, side.Caught));
        }
    }

    /// <summary>Se l'arma <paramref name="index"/> la porta la mano, o sta ancora dov'è appesa; dove sta, rispetto all'osso della mano o a ciò a cui è appesa; e quanto questo è girato.</summary>
    public (bool IsOnHand, ModelPose Local, Quaternion Lean) WeaponAt(int index) => (_weapons[index].IsOnHand, _weapons[index].Local, _weapons[index].Lean);

    /// <summary>La stessa, nello spazio del modello.</summary>
    public ModelPose WeaponInModel(int index, ModelPose[] posed)
    {
        var weapon = _weapons[index];
        return weapon.IsOnHand
            ? posed[weapon.Hand].Compose(weapon.Local)
            : posed[weapon.Stow].Compose(weapon.Spec.Hanger with { Rotation = weapon.Spec.Hanger.Rotation * weapon.Lean }).Compose(weapon.Local);
    }

    private static void Rush(WeaponSide side, float seconds)
    {
        if (side.Progress is > 0f and < 1f)
        {
            side.Go(side.IsInHand, seconds, HurrySeconds);
        }
    }

    private void Both(bool isDrawn, float seconds, float whole)
    {
        _right.Go(isDrawn, seconds, whole);
        _left.Go(isDrawn, seconds, whole);
    }

    private float At(float time)
    {
        var (grip, clear) = (_right.GripShare, _right.ClearShare);
        return time < StrikeSeconds[0] ? grip * time / StrikeSeconds[0]
            : time < StrikeSeconds[1] ? float.Lerp(grip, clear, (time - StrikeSeconds[0]) / (StrikeSeconds[1] - StrikeSeconds[0]))
            : Math.Min(1f, float.Lerp(clear, 1f, (time - StrikeSeconds[1]) / (StrikeSeconds[2] - StrikeSeconds[1])));
    }

    // Un braccio che il gesto non usa fa ciò che stava facendo.
    private Quaternion OfArm(WeaponSide side, int bone, Quaternion rotation) =>
        side.Weight > 0f && _clip?.Rotation(bone, side.Shown * _clip.Length) is { } wanted ? Quaternion.Slerp(rotation, wanted, side.Weight) : rotation;

    private sealed class Carried(CarriedWeapon spec, PoseRig rig, WeaponSide side)
    {
        public CarriedWeapon Spec { get; } = spec;

        public WeaponSide Side { get; } = side;

        public int Hand { get; } = rig.Find(spec.HandBone);

        public int Stow { get; } = rig.Find(spec.StowBone);

        /// <summary>L'arma che il pugno impugna e che sta su un altro osso del busto: lì la mano la deve cercare. Le altre stanno dove il gesto porta la mano.</summary>
        public bool IsHeldByFist { get; } = spec.HandBone.StartsWith("hand_", StringComparison.Ordinal) && spec.StowBone != "torso";

        public bool IsOnHand { get; set; }

        public ModelPose Local { get; set; } = spec.Stowed;

        public Quaternion Lean { get; set; } = Quaternion.Identity;
    }
}
