using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Che faccia ha adesso un personaggio (SNZ-147, ARCHITETTURA §7.4 «La faccia»): giocatore, NPC o nemico. Sotto c'è
/// l'espressione di fondo; sopra, quelle chieste per un tempo, che scadendo lasciano il posto a quella di prima. Il dolore di un
/// colpo passa davanti a tutte, e la morte davanti al dolore. Le facce delle azioni (SNZ-152) si vedono solo se nessuno ne ha chiesta una. Il battito di ciglia e la bocca di chi parla vanno da sé. Dà i nomi
/// delle pose: sulle ossa le mette chi disegna. <see cref="Step"/> non alloca.
/// </summary>
public sealed class FaceMotion
{
    /// <summary>La posa degli occhi chiusi, quella del battito.</summary>
    public const string ClosedEyes = "closed";

    /// <summary>Quante espressioni a tempo stanno una sull'altra; alla seguente si perde la più vecchia.</summary>
    public const int MaxTimed = 4;

    private readonly Registry<ExpressionId, ExpressionDef> _expressions;
    private readonly FaceParameters _parameters;
    private readonly Func<double> _random;
    private readonly ExpressionDef _pain;
    private readonly ExpressionDef _dead;

    // La prima è quella di fondo, senza tempo; l'ultima è quella che si vede.
    private readonly Layer[] _layers = new Layer[MaxTimed + 1];
    private int _last;
    private double _talkLeft;
    private double _mouthLeft;
    private int _talkMouth;
    private double _painLeft;
    private double _untilBlink;
    private double _blinkLeft;

    // Le azioni di azioni_faccia.json, ognuna col tempo che le resta, e quella che si vede (-1: nessuna).
    private readonly ActionState[] _actions;
    private readonly Dictionary<FaceActionId, int> _actionIndex = [];
    private int _acting = -1;
    private double _actingFor;
    private int _lastTurn;

    /// <param name="content">Le espressioni e i tempi.</param>
    /// <param name="random">Dà un numero a caso da 0 a 1, escluso.</param>
    public FaceMotion(ContentDb content, Func<double> random)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(random);
        _expressions = content.Expressions;
        _parameters = content.Parameters.Face;
        _random = random;
        var neutral = _expressions.TryGet(Neutral, out var plain) ? plain : new ExpressionDef(Neutral, "neutral", "open", "neutral");
        _pain = _expressions.TryGet(Pain, out var pain) ? pain : neutral;
        _dead = _expressions.TryGet(Dead, out var dead) ? dead : neutral with { Eyes = ClosedEyes, Blinks = false };
        _layers[0] = new Layer(neutral, FaceLook.Ahead, double.PositiveInfinity);
        _untilBlink = NextBlink();
        _actions = [.. content.FaceActions.All.Select(action => new ActionState(action, [.. action.Faces.Select(face => _expressions.Get(face.Expression))], action.Faces.Sum(face => face.Seconds)))];
        for (var index = 0; index < _actions.Length; index++)
        {
            _actionIndex[_actions[index].Action.Id] = index;
        }
    }

    /// <summary>L'espressione di chi non ne ha un'altra.</summary>
    public static ExpressionId Neutral { get; } = new("neutral");

    /// <summary>L'espressione di chi è colpito.</summary>
    public static ExpressionId Pain { get; } = new("hurt");

    /// <summary>L'espressione di chi è morto.</summary>
    public static ExpressionId Dead { get; } = new("dead");

    /// <summary>Vero se è morto: occhi chiusi, e niente altro si vede finché non si rialza.</summary>
    public bool IsDead { get; set; }

    /// <summary>L'espressione che si vede adesso.</summary>
    public ExpressionDef Shown => IsDead ? _dead : _painLeft > 0 ? _pain : _acting >= 0 && !IsAsked ? ActionFace : _layers[_last].Expression;

    /// <summary>L'espressione di fondo, a cui si torna quando finiscono quelle a tempo.</summary>
    public ExpressionId Resting => _layers[0].Expression.Id;

    /// <summary>L'azione che la faccia seguirebbe adesso, anche se sotto a un'altra; <c>null</c> se nessuna.</summary>
    public FaceActionId? Acting => _acting >= 0 ? _actions[_acting].Action.Id : null;

    /// <summary>
    /// Vero se qualcuno ha chiesto una faccia (un dialogo, una cutscene, un comando): a tempo, o di fondo e non neutra. Passa davanti
    /// alle azioni.
    /// </summary>
    public bool IsAsked => _last > 0 || Resting != Neutral;

    /// <summary>Se sta parlando.</summary>
    public bool IsTalking => _talkLeft > 0;

    /// <summary>La posa delle sopracciglia.</summary>
    public string Brows => Shown.Brows;

    /// <summary>La posa degli occhi.</summary>
    public string Eyes => _blinkLeft > 0 && Shown.Blinks ? ClosedEyes : Shown.Eyes;

    /// <summary>La posa della bocca.</summary>
    public string Mouth => IsTalking && !IsDead && _painLeft <= 0 ? _parameters.TalkMouths[_talkMouth] : Shown.Mouth;

    /// <summary>Dove guarda.</summary>
    public FaceLook Look => _layers[_last].Look;

    /// <summary>
    /// Mostra un'espressione per <paramref name="seconds"/> secondi, poi torna quella di prima. Con 0 resta: diventa quella di
    /// fondo, e quelle a tempo finiscono. Falso, e non cambia niente, se l'espressione non c'è o la durata non è un tempo.
    /// </summary>
    public bool Show(ExpressionId id, double seconds = 0, FaceLook look = FaceLook.Ahead)
    {
        if (id.Value is null || !_expressions.TryGet(id, out var expression) || !(seconds >= 0 && double.IsFinite(seconds)))
        {
            return false;
        }

        if (seconds <= 0)
        {
            _last = 0;
            _layers[0] = new Layer(expression, look, double.PositiveInfinity);
            return true;
        }

        if (_last == MaxTimed)
        {
            Remove(1);
        }

        _layers[++_last] = new Layer(expression, look, seconds);
        return true;
    }

    /// <summary>Muove la bocca per <paramref name="seconds"/> secondi da adesso; con 0 smette. Falso se la durata non è un tempo.</summary>
    public bool Talk(double seconds)
    {
        if (!(seconds >= 0 && double.IsFinite(seconds)))
        {
            return false;
        }

        _talkLeft = seconds;
        return true;
    }

    /// <summary>È stato colpito: la faccia di dolore, per il suo tempo.</summary>
    public void Hurt() => _painLeft = _parameters.HurtSeconds;

    /// <summary>
    /// Comincia un'azione di <c>azioni_faccia.json</c>; una che dura poi si tiene con <see cref="Hold"/>. Fra più azioni si vede quella che ha la
    /// precedenza, poi l'ultima cominciata; a pari precedenza non prima di <c>face.actionLeastSeconds</c> dalla faccia di adesso.
    /// Un'azione senza riga, o di un morto, non fa niente.
    /// </summary>
    public void Act(FaceActionId action) => Act(action, isNew: true);

    /// <summary>L'azione dura ancora, da dire a ogni fotogramma: se non era in corso comincia, se no resta al suo posto fra le altre.</summary>
    public void Hold(FaceActionId action) => Act(action, isNew: false);

    private void Act(FaceActionId action, bool isNew)
    {
        if (IsDead || !_actionIndex.TryGetValue(action, out var index))
        {
            return;
        }

        ref var state = ref _actions[index];
        if (isNew || state.Left <= 0)
        {
            state.Turn = ++_lastTurn;
        }

        state.Left = state.Seconds;
        ChooseAction();
    }

    /// <summary>Passa il tempo.</summary>
    public void Step(double seconds)
    {
        for (var index = _last; index > 0; index--)
        {
            _layers[index].Left -= seconds;
            if (_layers[index].Left <= 0)
            {
                Remove(index);
            }
        }

        _painLeft = Math.Max(0, _painLeft - seconds);
        StepActions(seconds);
        StepTalk(seconds);
        StepBlink(seconds);
    }

    /// <summary>
    /// Ciò che è in corso, dal fondo in su, per chi arriva adesso: richiamando <see cref="Show"/> nello stesso ordine si ha la
    /// stessa faccia. Vuoto se è quella di chi non ha fatto niente.
    /// </summary>
    /// <param name="talkSeconds">Per quanto parla ancora.</param>
    public IReadOnlyList<(ExpressionId Expression, double Seconds, FaceLook Look)> Running(out double talkSeconds)
    {
        talkSeconds = _talkLeft;
        return _last == 0 && Resting == Neutral && Look == FaceLook.Ahead
            ? []
            : [.. _layers.Take(_last + 1).Select(layer => (layer.Expression.Id, double.IsFinite(layer.Left) ? layer.Left : 0, layer.Look))];
    }

    private void Remove(int index)
    {
        for (; index < _last; index++)
        {
            _layers[index] = _layers[index + 1];
        }

        _last--;
    }

    private ExpressionDef ActionFace
    {
        get
        {
            ref readonly var state = ref _actions[_acting];
            var passed = state.Seconds - state.Left;
            var face = 0;
            while (face < state.Faces.Length - 1 && passed >= state.Action.Faces[face].Seconds)
            {
                passed -= state.Action.Faces[face++].Seconds;
            }

            return state.Faces[face];
        }
    }

    private void StepActions(double seconds)
    {
        _actingFor += seconds;
        for (var index = 0; index < _actions.Length; index++)
        {
            _actions[index].Left = Math.Max(0, _actions[index].Left - seconds);
        }

        ChooseAction();
    }

    private void ChooseAction()
    {
        var best = -1;
        for (var index = 0; index < _actions.Length; index++)
        {
            if (_actions[index].Left > 0 && (best < 0 || (_actions[index].Action.Priority, _actions[index].Turn).CompareTo((_actions[best].Action.Priority, _actions[best].Turn)) > 0))
            {
                best = index;
            }
        }

        var isTooSoon = best >= 0 && _acting >= 0 && _actions[_acting].Left > 0 && _actingFor < _parameters.ActionLeastSeconds
            && _actions[best].Action.Priority == _actions[_acting].Action.Priority;
        if (best != _acting && !isTooSoon)
        {
            (_acting, _actingFor) = (best, 0);
        }
    }

    private void StepTalk(double seconds)
    {
        _talkLeft = Math.Max(0, _talkLeft - seconds);
        _mouthLeft = Math.Max(0, _mouthLeft - seconds);
        if (IsTalking && _mouthLeft <= 0)
        {
            // Una delle altre: mai la stessa due volte.
            var others = _parameters.TalkMouths.Count - 1;
            _talkMouth = (_talkMouth + 1 + (int)(_random() * others)) % (others + 1);
            _mouthLeft = _parameters.TalkMouthSeconds;
        }
    }

    private void StepBlink(double seconds)
    {
        _blinkLeft = Math.Max(0, _blinkLeft - seconds);
        _untilBlink -= seconds;
        if (_untilBlink <= 0)
        {
            _blinkLeft = _parameters.BlinkSeconds;
            _untilBlink = _parameters.BlinkSeconds + NextBlink();
        }
    }

    private double NextBlink() => _parameters.BlinkMinSeconds + (_random() * (_parameters.BlinkMaxSeconds - _parameters.BlinkMinSeconds));

    private record struct ActionState(FaceActionDef Action, ExpressionDef[] Faces, double Seconds)
    {
        /// <summary>Quanto le resta; 0 se non è in corso.</summary>
        public double Left { get; set; }

        /// <summary>Quando è cominciata, rispetto alle altre.</summary>
        public int Turn { get; set; }
    }

    private record struct Layer(ExpressionDef Expression, FaceLook Look, double Left);
}
