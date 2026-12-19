using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Models;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// SNZ-377 (la persona, 18/12, su Fucina e Laboratorio): fra due postazioni il corpo cammina davvero, rivolto dove va, al passo di chi
/// cammina e con le gambe che camminano (niente scivolata a corpo fermo, «moonwalking»), e le braccia libere; le postazioni stanno in fila
/// nell'ordine del lavoro, a pochi passi l'una dall'altra. Prima di cominciare la spiegazione del minigioco, con ogni fase, i tasti della
/// tastiera e del controller e che cosa conta per la qualità; si chiude con Lavora, e «Non mostrare più» resta nelle impostazioni. Mentre si
/// lavora, in alto al centro, la barra degli step con le fasi fatte, quella in corso e la qualità fin qui.
/// </summary>
public static partial class HandworkCheck
{
    // Fra due postazioni del giro, una dopo l'altra, la strada non è più lunga di così (in metri): le postazioni stanno in fila.
    private const float LegMetersMost = 4.5f;

    // Chi cammina guarda dove va: al più tanti gradi fra il davanti del corpo e il passo; oltre, solo attorno a uno spigolo stretto (dove il
    // giro si spalma) e in non più di un passo su venti, e mai di lato o all'indietro.
    private const float WalkDegreesMost = 50f;

    private const float BackwardDegrees = 80f;

    private static readonly StringName HideName = "interact";

    /// <summary>Come chi gioca la prima volta: ogni spiegazione si vede (tutorials.json, nella cartella dei salvataggi della prova).</summary>
    private static void ShowEveryTutorial()
    {
        foreach (var structure in new[] { Forge.Value, Laboratory.Value })
        {
            HandworkTutorialSettings.Set(structure, false);
        }
    }

    /// <summary>
    /// La spiegazione appena cominciato il lavoro: le fasi della struttura coi loro testi, il corpo fermo; con <paramref name="hide"/> si spunta
    /// «Non mostrare più» (Interagisci), poi Lavora la chiude e si parte. <paramref name="kinds"/> sono le fasi attese, nell'ordine.
    /// </summary>
    private static async Task<List<string>> Tutorial(Node host, TestPlay play, HandworkScreen handwork, string where, string structure, IReadOnlyList<string> kinds, bool hide)
    {
        var failures = new List<string>();
        await Until(host, () => handwork.IsTutorialShown, 30);
        if (!handwork.IsTutorialShown || !handwork.TutorialPanel.IsVisibleInTree())
        {
            failures.Add($"{where}: cominciato il lavoro non si vede la spiegazione del minigioco");
            return failures;
        }

        var body = play.Player.GlobalPosition;
        await Seconds(host, 0.5);
        var rows = handwork.TutorialRows;
        var expected = kinds.Select(kind => TranslationServer.Translate($"handwork.phase.{kind}").ToString()).ToList();
        if (!rows.Select(row => row.Phase).SequenceEqual(expected))
        {
            failures.Add($"{where}: la spiegazione ha le fasi {string.Join(", ", rows.Select(row => row.Phase))}, e non {string.Join(", ", expected)}");
        }

        foreach (var (phase, keys, doing, quality) in rows)
        {
            if (doing.Length < 12 || quality.Length < 12 || doing.Contains('{', StringComparison.Ordinal) || quality.Contains('{', StringComparison.Ordinal) || doing.StartsWith("handwork.", StringComparison.Ordinal))
            {
                failures.Add($"{where}: nella spiegazione «{phase}» dice «{doing}» e «{quality}»");
            }

            // SNZ-377, la persona: i tasti si vedono come negli inviti del gioco, il riquadro col simbolo del tasto della periferica in uso, e
            // non si scrivono «questo o quello».
            if (keys.Count == 0 || keys.Any(key => key.ThemeTypeVariation != "InviteKey" || key.Text.Length == 0))
            {
                failures.Add($"{where}: nella spiegazione «{phase}» i tasti non sono riquadri come negli inviti ({string.Join(", ", keys.Select(key => $"{key.ThemeTypeVariation} «{key.Text}»"))})");
            }
        }

        // Con la tastiera e il mouse (la periferica della prova): Lavora è il clic sinistro, e il controller (RT) non c'è.
        var first = rows.Count > 0 ? rows[0].Keys : [];
        var all = string.Join(" ", rows.Select(row => $"{string.Join(" ", row.Keys.Select(key => key.Text))} {row.Do} {row.Quality}")) + $" {handwork.TutorialStart.Text} {handwork.TutorialHide.Text}";
        if (first.Count != 1 || first[0].Text != "Clic sinistro" || handwork.TutorialStartKey.Text != "Clic sinistro" || handwork.TutorialStartKey.ThemeTypeVariation != "InviteKey"
            || handwork.TutorialHideKey.Text.Length == 0 || handwork.TutorialHide.Text.Length == 0 || all.Contains("RT", StringComparison.Ordinal) || all.Contains("Clic sinistro o", StringComparison.Ordinal))
        {
            failures.Add($"{where}: la spiegazione non mostra il tasto della periferica in uso («{string.Join(", ", first.Select(key => key.Text))}», «{handwork.TutorialStartKey.Text}» {handwork.TutorialStart.Text}, «{handwork.TutorialHideKey.Text}» {handwork.TutorialHide.Text}): {all}");
        }

        if (play.Player.GlobalPosition.DistanceTo(body) > 0.01f || handwork.Play?.State != HandworkPlayState.Ready)
        {
            failures.Add($"{where}: mentre si legge la spiegazione il corpo si sposta di {play.Player.GlobalPosition.DistanceTo(body):0.00} m, il lavoro è {handwork.Play?.State}");
        }

        if (hide)
        {
            await Push(host, Action(HideName, true));
            await Push(host, Action(HideName, false));
            if (!handwork.TutorialHide.ButtonPressed)
            {
                failures.Add($"{where}: Interagisci non spunta «Non mostrare più»");
            }
        }

        await Push(host, Act(true));
        await Push(host, Act(false));
        await Frames(host, 2);
        if (handwork.IsTutorialShown || handwork.TutorialPanel.Visible || !handwork.IsMoving && !handwork.IsPlaying)
        {
            failures.Add($"{where}: Lavora non chiude la spiegazione (si vede {handwork.TutorialPanel.Visible}, si va alla postazione {handwork.IsMoving})");
        }

        // Fuori dalle impostazioni, che restano alla loro versione (tutorials.json).
        if (HandworkTutorialSettings.Hides(structure) != hide)
        {
            failures.Add($"{where}: dopo la spiegazione tutorials.json dice «non mostrare più» {HandworkTutorialSettings.Hides(structure)}, e non {hide}");
        }

        if (new SettingsStore(SaveLocation.OpenStorage()).LoadOrCreate(Guid.NewGuid) is not { IsSuccess: true, Value.SchemaVersion: SettingsSchema.CurrentVersion })
        {
            failures.Add($"{where}: le impostazioni non sono alla loro versione {SettingsSchema.CurrentVersion}");
        }

        return failures;
    }

    // Le strade fra due postazioni una dopo l'altra, nel giro: al più LegMetersMost.
    private static IEnumerable<string> Legs(LevelPlace level, HandworkScreen handwork, Vector3 structure, HandworkStation[] round, string where)
    {
        for (var leg = 1; leg < round.Length; leg++)
        {
            if (handwork.StationAt(level, structure, round[leg - 1]) is not { } from || handwork.StationAt(level, structure, round[leg]) is not { } to)
            {
                continue;
            }

            var path = handwork.PathBetween(level, from.At, to.At);
            var length = 0f;
            for (var point = 1; point < path.Length; point++)
            {
                length += new Vector2(path[point].X - path[point - 1].X, path[point].Z - path[point - 1].Z).Length();
            }

            if (length > LegMetersMost)
            {
                yield return $"{where}: da {round[leg - 1]} a {round[leg]} si cammina {length:0.0} m (al più {LegMetersMost} m: le postazioni non sono in fila nell'ordine del lavoro)";
            }
        }
    }

    /// <summary>
    /// Il passo fra le postazioni, fotogramma per fotogramma: dove va il corpo e dove guarda, quanto va veloce, se le gambe camminano e se le
    /// braccia sono libere.
    /// </summary>
    private sealed class WalkWatch(TestPlay play, HandworkScreen handwork, float walkSpeed, string where)
    {
        private readonly List<string> _backward = [];
        private Vector3? _last;
        private (Vector3 At, ulong Ticks)? _window;
        private int _steps;
        private int _turning;
        private float _fastest;
        private float _legs;
        private bool _armsFree;

        public void See()
        {
            var body = play.Player.GlobalPosition;
            var now = Time.GetTicksUsec();
            if (!handwork.IsMoving)
            {
                (_last, _window) = (null, null);
                return;
            }

            if (_last is not { } last)
            {
                (_last, _window) = (body, (body, now));
                return;
            }

            var moved = new Vector2(body.X - last.X, body.Z - last.Z);
            if (moved.Length() < 0.005f)
            {
                return;
            }

            _steps++;
            _last = body;
            // La velocità su almeno un decimo di secondo: i fotogrammi senza finestra arrivano a coppie (14 ms e 1 ms, ARCHITETTURA §9.5).
            _window ??= (body, now);
            var seconds = (now - _window.Value.Ticks) / 1_000_000f;
            if (seconds >= 0.1f)
            {
                var span = new Vector2(body.X - _window.Value.At.X, body.Z - _window.Value.At.Z).Length();
                _fastest = Mathf.Max(_fastest, span / seconds);
                _window = (body, now);
            }
            var yaw = play.Player.Rotation.Y;
            var facing = new Vector2(-Mathf.Sin(yaw), -Mathf.Cos(yaw));
            var degrees = Mathf.RadToDeg(facing.AngleTo(moved));
            if (Mathf.Abs(degrees) > WalkDegreesMost)
            {
                _turning++;
            }

            if (Mathf.Abs(degrees) > BackwardDegrees)
            {
                _backward.Add($"({body.X:0.0}; {body.Z:0.0}) guarda a {degrees:0}° dal passo");
            }

            // Le gambe: la velocità che vede chi anima, in avanti rispetto al corpo.
            var velocity = play.Player.Animator.Velocity;
            var ahead = velocity.Dot(-play.Player.GlobalBasis.Z);
            _legs = Mathf.Max(_legs, ahead);
            if (handwork.IsWalking && play.Player.Animator.ForgeGesture is null)
            {
                _armsFree = true;
            }
        }

        public IEnumerable<string> Failures()
        {
            if (_steps < 5)
            {
                yield return $"{where}: fra le postazioni il corpo si è mosso solo {_steps} volte";
                yield break;
            }

            if (_backward.Count > 0 || _turning > _steps / 20)
            {
                yield return $"{where}: fra le postazioni il corpo va di lato o all'indietro in {_backward.Count} passi su {_steps} (scivola o va all'indietro), e oltre {WalkDegreesMost}° in {_turning}: {string.Join("; ", _backward.Take(3))}";
            }

            // Alla velocità di chi cammina (con lo scarto della misura fra un fotogramma e l'altro).
            if (_fastest > walkSpeed * 1.35f)
            {
                yield return $"{where}: fra le postazioni il corpo va fino a {_fastest:0.0} m/s, e chi cammina va a {walkSpeed:0.0}";
            }

            if (_legs < walkSpeed * 0.5f)
            {
                yield return $"{where}: fra le postazioni le gambe non camminano: in avanti al più {_legs:0.0} m/s (chi cammina va a {walkSpeed:0.0})";
            }

            if (!_armsFree)
            {
                yield return $"{where}: camminando fra le postazioni le braccia restano nella posa del lavoro";
            }
        }
    }

    // SNZ-377: quanti comandi la prova ha dato fin qui (Push), per sapere se un gesto dello strumento ne segue uno.
    private static int _pushed;

    /// <summary>
    /// Lo strumento in mano si muove solo col comando del giocatore (SNZ-377): una clip del lavoro a mano che parte (o riparte) senza un
    /// comando dato dalla prova da quando si è guardato l'ultima volta è uno strumento che va da solo. Alzare il pezzo dall'acqua a fine tempra
    /// è la fine della fase, non un gesto.
    /// </summary>
    private sealed class StillToolWatch(CharacterAnimator animator, string where)
    {
        private readonly List<string> _alone = [];
        private string? _clip;
        private float _time;
        private int _pushedSeen;

        public void See(HandworkPlay work)
        {
            var (clip, time) = (animator.ForgeGesture, animator.ForgeTime);
            var started = clip is not null && clip != CharacterMotion.ForgeQuenchLift
                && ((clip != _clip && time > 0f) || (clip == _clip && (time < _time - 0.001f || (_time <= 0f && time > 0f))));
            if (started && _pushed == _pushedSeen && _alone.Count < 5)
            {
                _alone.Add($"{clip} in {work.Phase?.TypeName} {work.Moment} a {time:0.00} s");
            }

            (_clip, _time, _pushedSeen) = (clip, time, _pushed);
        }

        public IEnumerable<string> Failures()
        {
            if (_alone.Count > 0)
            {
                yield return $"{where}: lo strumento in mano si muove senza un comando: {string.Join("; ", _alone)}";
            }
        }
    }

    /// <summary>
    /// La barra degli step mentre si gioca: in alto al centro, un segmento per fase, fatti quelli con un punteggio, in corso quello della fase, e
    /// la qualità fin qui.
    /// </summary>
    private sealed class StepsWatch(HandworkScreen handwork, string where)
    {
        private readonly HashSet<string> _wrong = [];
        private readonly HashSet<string> _qualities = [];

        public void See(HandworkPlay work)
        {
            var states = handwork.StepStates;
            var expected = Enumerable.Range(0, work.PhaseCount).Select(step => step < work.Scores.Count ? 2 : step == work.PhaseIndex ? 1 : 0);
            if (!states.SequenceEqual(expected))
            {
                _wrong.Add($"fase {work.PhaseIndex + 1}: {string.Join("", states)} e non {string.Join("", expected)}");
            }

            var quality = work.Quality is { } value ? $"Qualità {value}%" : "Qualità —";
            if (handwork.QualityLabel.Text != quality)
            {
                _wrong.Add($"fase {work.PhaseIndex + 1}: «{handwork.QualityLabel.Text}» e non «{quality}»");
            }

            _qualities.Add(handwork.QualityLabel.Text);
            var bar = handwork.StepsBar.GetGlobalRect();
            var screen = handwork.GetViewportRect().Size;
            if (!handwork.StepsBar.IsVisibleInTree() || Mathf.Abs(bar.GetCenter().X - (screen.X / 2f)) > 2f || bar.Position.Y > screen.Y * 0.15f || bar.Size.X < 100f)
            {
                _wrong.Add($"la barra si vede {handwork.StepsBar.IsVisibleInTree()} in {bar} su {screen}: non in alto al centro");
            }
        }

        public IEnumerable<string> Failures()
        {
            if (_wrong.Count > 0)
            {
                yield return $"{where}: la barra degli step non torna: {string.Join("; ", _wrong.Take(4))}";
            }

            if (!_qualities.Any(text => text.EndsWith('%')))
            {
                yield return $"{where}: la barra degli step non ha mai detto la qualità in percentuale ({string.Join(" | ", _qualities)})";
            }
        }
    }

    // Le fasi della spiegazione, come le dà Sanzen.Core.
    private static string[] TutorialKinds(ContentDb content, Sanzen.Core.Data.Ids.RecipeId recipe) =>
        [.. HandworkTutorial.PhasesOf(content.Recipes.Get(recipe), content.Recipes.All).Select(HandworkTutorial.KindOf)];
}
