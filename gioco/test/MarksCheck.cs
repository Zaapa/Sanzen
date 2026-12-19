using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 dei segni di ciò che è fuori schermo (SNZ-94, RF-104), dalla scena principale e in una partita da soli, coi
/// compagni detti dalla prova: quelli veri, coi dati della rete, li guarda strumenti/test-combattimento. Senza finestra lo
/// schermo è di 64 pixel, perciò il gioco gira qui dentro uno schermo suo, di 1920 × 1080 e poi come la finestra di partenza. Si guarda quali segni ci sono e dove
/// (<see cref="OffscreenMarks.Shown"/>): come sono disegnati lo giudica la persona.
/// </summary>
public sealed class MarksCheck : ICompanionSight
{
    private const float Degree = Mathf.Pi / 180f;
    private static readonly Vector2I[] Screens = [new(1920, 1080), new(1152, 648)];
    private static readonly Vector3 Place = new(-2f, 0f, 6f);

    private readonly List<string> _failures = [];
    private readonly List<CompanionInSight> _companions = [];
    private readonly SubViewport _screen;
    private readonly Main _main;

    private MarksCheck(SubViewport screen, Main main)
    {
        _screen = screen;
        _main = main;
    }

    private Vector2I Screen => _screen.Size;

    private TestPlay Play => (TestPlay)_main.World.GetChild(0);

    private OffscreenMarks Marks => Play.Marks;

    private ThirdPersonCamera Camera => Play.GetNode<ThirdPersonCamera>("ThirdPersonCamera");

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        if (SaveLocation.FromCommandLine() is not { } root)
        {
            return ["segni: la prova non ha la cartella di prova dopo --"];
        }

        Localization.SetLanguage("it", persist: false);
        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        var screen = new SubViewport { Size = Screens[0] };
        host.AddChild(screen);
        var main = mainScene.Instantiate<Main>();
        screen.AddChild(main);
        try
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            CameraOptions.Use(CameraSettings.Default);
            StartAlone(main);
            var check = new MarksCheck(screen, main);
            await check.Physics(2);
            check.Expect(check.Marks.Shown.Count == 0, "da soli c'è già un segno");
            check.Marks.Companions = check;
            await check.ACompanionIsOnTheRightSide();
            await check.TheMarkGivesWayToTheNameWhenTheCompanionComesIntoView();
            await check.TheNameIsAboveTheHeadWithTheHealth();
            await check.ABlowTurnsWithTheCamera();
            await check.TheFrontViewShowsWhatIsBehind();
            await check.TheThreat();
            foreach (var size in Screens)
            {
                screen.Size = size;
                await check.ACompanionStaysOnTheEdge();
                await check.NothingIsCovered();
            }

            screen.Size = Screens[0];
            await check.WithAScreenOpenThereAreNone();
            await check.ItIsCheap();
            return check._failures;
        }
        finally
        {
            host.GetTree().Paused = false;
            Localization.SetLanguage("it", persist: false);
            CameraOptions.Use(CameraSettings.Default);
            screen.RemoveChild(main);
            main.Free();
            host.RemoveChild(screen);
            screen.Free();
            DeleteDirectory(campaigns);
        }
    }

    public void AddTo(List<CompanionInSight> companions) => companions.AddRange(_companions);

    private static void StartAlone(Main main)
    {
        var content = main.Simulation!.Content;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var fighter = content.Classes.All.First(definition => definition.BasicAttack is not null);
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-94", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, fighter.Id, content.Jobs.All[0].Id, Main.BaseCampStart)).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
    }

    // Un compagno fermo a nord: guardando a ovest è a destra, a sud alle spalle, a est a sinistra.
    private async Task ACompanionIsOnTheRightSide()
    {
        Companions(("Aiko", Place + new Vector3(0f, 0f, -8f)));
        foreach (var (language, yaw, side) in new (string, float, ScreenSide)[]
                 {
                     ("it", 90f, ScreenSide.Right), ("en", 180f, ScreenSide.Bottom), ("it", -90f, ScreenSide.Left),
                 })
        {
            Localization.SetLanguage(language, persist: false);
            await Look(yaw, -12f);
            var mark = Marks.Shown.Count == 1 ? Marks.Shown[0] : default;
            // In basso, sopra la vita (SNZ-220: in basso al centro) il segno si appoggia alle barre.
            var bars = Play.Hud.Bars.GetGlobalRect();
            var floor = mark.Box.Right > bars.Position.X && mark.Box.Left < bars.End.X ? Math.Min(Screen.Y, bars.Position.Y + Marks.Margin) : Screen.Y;
            var gap = side switch
            {
                ScreenSide.Right => Screen.X - mark.Box.Right,
                ScreenSide.Bottom => floor - mark.Box.Bottom,
                _ => mark.Box.Left,
            };
            Expect(mark.Kind == MarkKind.CompanionAway && mark.Side == side && Math.Abs(gap - Marks.Margin) < 0.5f && mark.Text == "Aiko · 8 m",
                $"con la camera a {yaw}° il compagno a nord ha {Describe()}, atteso «Aiko · 8 m» dal lato {side}");
        }

        Localization.SetLanguage("it", persist: false);
        await Look(0f, -12f);
        Expect(Marks.Shown is [{ Kind: MarkKind.CompanionInView, Text: "Aiko" }], $"guardando il compagno a nord c'è {Describe()}, non il nome sopra di lui");
        _companions.Clear();
        await Frames(2);
        Expect(Marks.Shown.Count == 0, $"senza compagni nel luogo c'è {Describe()}");
    }

    // Se è inquadrato lo dice il motore: il conto di Sanzen.Core deve dire lo stesso, a ogni angolo.
    private async Task TheMarkGivesWayToTheNameWhenTheCompanionComesIntoView()
    {
        var at = Place + new Vector3(0f, 0f, -8f);
        Companions(("Aiko", at));
        var changes = 0;
        bool? before = null;
        for (var yaw = -180; yaw <= 180; yaw += 4)
        {
            await Look(yaw, yaw % 3 * 10f, frames: 1);
            var inView = new[] { 0.1f, 1f, 1.7f }.Any(height => IsFramed(at + (Vector3.Up * height)));
            Expect(Marks.Shown.Count == 1 && Marks.Shown[0].Kind == (inView ? MarkKind.CompanionInView : MarkKind.CompanionAway),
                $"con la camera a {yaw}° il compagno {(inView ? "è" : "non è")} inquadrato e c'è {Describe()}");
            changes += before is { } was && was != inView ? 1 : 0;
            before = inView;
        }

        Expect(changes == 2, $"in un giro il compagno entra ed esce dall'inquadratura {changes} volte, attese 2");
    }

    private async Task TheNameIsAboveTheHeadWithTheHealth()
    {
        var at = Place + new Vector3(-2f, 0f, -6f);
        _companions.Clear();
        _companions.Add(new CompanionInSight(Guid.NewGuid(), "Aiko", at, 30, 120));
        await Look(0f, -12f);
        var above = Camera.UnprojectPosition(at + (Vector3.Up * Marks.NameHeight));
        var mark = Marks.Shown.FirstOrDefault();
        Expect(mark.Kind == MarkKind.CompanionInView && Math.Abs(mark.Box.Center.X - above.X) < 0.5f && Math.Abs(mark.Box.Bottom - above.Y) < 0.5f && mark.Health == 0.25f,
            $"il nome sta in {mark.Box} con la vita a {mark.Health}, atteso sopra ({above.X:0}, {above.Y:0}) con 0,25");

        // Accovacciato, il nome scende con la testa (SNZ-112).
        _companions[0] = _companions[0] with { Lowered = 0.35f };
        await Frames(2);
        above = Camera.UnprojectPosition(at + (Vector3.Up * (Marks.NameHeight - 0.35f)));
        Expect(Marks.Shown is [{ } lowered] && Math.Abs(lowered.Box.Bottom - above.Y) < 0.5f, $"accovacciato il nome sta in {Marks.Shown.FirstOrDefault().Box}, atteso sopra {above.Y:0}");
        _companions[0] = _companions[0] with { Health = 0, MaxHealth = 0 };
        await Frames(2);
        Expect(Marks.Shown is [{ Health: < 0f }], "di un compagno di cui non si sa la vita la barra c'è lo stesso");
        _companions.Clear();
    }

    private async Task ABlowTurnsWithTheCamera()
    {
        var dummy = Play.Dummy!;
        var start = dummy.GlobalPosition;
        await MoveDummy(Place + new Vector3(0f, 0f, -4f));
        await Look(0f, -12f);
        Hit();
        foreach (var (yaw, expected, behind) in new[] { (0f, 0f, false), (90f, 90f, false), (-90f, -90f, false), (180f, 180f, true) })
        {
            await Look(yaw, -12f, frames: 1);
            var bearing = Marks.Shown.Count == 1 ? Marks.Shown[0].Bearing : float.NaN;
            Expect(Marks.Shown is [{ Kind: MarkKind.Blow }] && Math.Abs(Mathf.AngleDifference(bearing, expected * Degree)) < Degree && ScreenView.IsBehind(bearing) == behind,
                $"colpiti da nord, con la camera a {yaw}° c'è {Describe()}, atteso un arco a {expected}°");
        }

        // Un altro colpo, da est: due archi; lo stesso di nuovo no. Poi spariscono.
        Hit();
        await MoveDummy(Place + new Vector3(4f, 0f, 0f));
        Hit();
        await Look(0f, -12f, frames: 1);
        var from = Marks.Shown.Where(mark => mark.Kind == MarkKind.Blow).Select(mark => Mathf.RoundToInt(mark.Bearing / Degree)).Order().ToList();
        Expect(from.SequenceEqual([0, 90]), $"con due colpi da davanti e uno da destra gli archi sono a {string.Join(", ", from)}°, attesi a 0 e 90");
        Marks._Process(Marks.BlowSeconds * 0.9);
        var late = Marks.Shown.Count(mark => mark is { Kind: MarkKind.Blow, Strength: > 0f and < 0.5f });
        Marks._Process(Marks.BlowSeconds * 0.2);
        Expect(late == 2 && Marks.Shown.Count == 0, $"dopo un secondo c'è ancora {Describe()}; poco prima gli archi che sfumavano erano {late}");

        Marks.ShowTowards(MarkKind.Blow, Vector3.Left, 1);
        await Frames(2);
        Expect(Marks.Shown is [{ Kind: MarkKind.Blow }] && Math.Abs(Marks.Shown[0].Bearing + (Mathf.Pi / 2f)) < Degree, $"dando solo la direzione ovest c'è {Describe()}");
        Marks._Process(2);
        await MoveDummy(start);
    }

    // SNZ-91: tenendo V si guarda alle spalle, e i segni sono giusti per ciò che si vede.
    private async Task TheFrontViewShowsWhatIsBehind()
    {
        var start = Play.Dummy!.GlobalPosition;
        await MoveDummy(Place + new Vector3(0f, 0f, 4f));
        Companions(("Aiko", Place + new Vector3(-1f, 0f, 8f)), ("Bruno", Place + new Vector3(0f, 0f, -8f)));
        await Look(0f, -12f);
        Hit();
        await Frames(1);
        var usual = (Of("Aiko").Kind, Of("Bruno").Kind, Behind: ScreenView.IsBehind(Blow().Bearing));
        Push(new InputEventKey { PhysicalKeycode = Key.V, Keycode = Key.V, Pressed = true });
        Camera._Process(5);
        await Frames(1);
        Hit();
        await Frames(1);
        var front = (Of("Aiko").Kind, Of("Bruno").Kind, Behind: ScreenView.IsBehind(Blow().Bearing));
        var side = Of("Bruno").Side;
        Push(new InputEventKey { PhysicalKeycode = Key.V, Keycode = Key.V, Pressed = false });
        Camera._Process(5);
        Marks._Process(2);
        Expect(usual == (MarkKind.CompanionAway, MarkKind.CompanionInView, true) && front == (MarkKind.CompanionInView, MarkKind.CompanionAway, false) && side == ScreenSide.Bottom,
            $"dietro, davanti e un colpo alle spalle: di solito {usual}, tenendo V {front}, con chi era davanti dal lato {side}");
        _companions.Clear();
        await MoveDummy(start);

        ShownMark Blow() => Marks.Shown.FirstOrDefault(mark => mark.Kind == MarkKind.Blow);
    }

    private async Task TheThreat()
    {
        var dummy = Play.Dummy!;
        var start = dummy.GlobalPosition;
        await MoveDummy(Place + new Vector3(5f, 0f, 0f));
        await Look(0f, -12f);
        Push(new InputEventKey { PhysicalKeycode = TestPlay.ThreatKey, Keycode = TestPlay.ThreatKey, Pressed = true });
        await Frames(2);
        Expect(Marks.Shown is [{ Kind: MarkKind.Threat, Side: ScreenSide.Right }], $"col comando di prova e il nemico a destra c'è {Describe()}, atteso l'avviso a destra");
        await MoveDummy(Place + new Vector3(-5f, 0f, 0f));
        Expect(Marks.Shown is [{ Kind: MarkKind.Threat, Side: ScreenSide.Left }], $"il nemico passa a sinistra e c'è {Describe()}: l'avviso non lo segue");
        await Look(90f, -12f);
        Expect(Marks.Shown.Count == 0, $"col nemico inquadrato c'è {Describe()}");
        await Look(0f, -12f);
        var back = Marks.Shown.Count;
        Marks.Hide(dummy);
        await Frames(2);
        Expect(back == 1 && Marks.Shown.Count == 0, $"fuori dall'inquadratura gli avvisi sono {back}, e tolto c'è {Describe()}");
        await MoveDummy(start);
    }

    // Girando piano la camera il segno corre lungo il bordo: un fotogramma fuori posto si vede come un lampo.
    private async Task ACompanionStaysOnTheEdge()
    {
        Play.Hud.Visible = false;
        Play.LevelNotice.Label.Visible = false;
        foreach (var name in new[] { "Bruno", "Matteo" })
        {
            Companions((name, Place + new Vector3(0f, 0f, -8f)));
            var (away, astray) = (0, 0);
            for (var yaw = 40f; yaw <= 320f; yaw += 0.5f)
            {
                await Look(yaw, -12f, frames: 1);
                var box = Marks.Shown.Count == 1 ? Marks.Shown[0].Box : default;
                var gap = Math.Min(Math.Min(box.Left, box.Top), Math.Min(Screen.X - box.Right, Screen.Y - box.Bottom));
                var isAway = Marks.Shown is [{ Kind: MarkKind.CompanionAway }];
                away += isAway ? 1 : 0;
                astray += isAway && Math.Abs(gap - Marks.Margin) > 0.5f ? 1 : 0;
            }

            Expect(away > 400 && astray == 0, $"{Screen}: girando la camera il segno di {name} è lontano dal bordo in {astray} viste su {away}");
        }

        Play.Hud.Visible = true;
    }

    // Tre compagni vicini fra loro, una minaccia e tutti i riquadri dell'HUD, girando in ogni verso.
    private async Task NothingIsCovered()
    {
        Companions(("Aiko", Place + new Vector3(-1f, 0f, -9f)), ("Un nome molto lungo", Place + new Vector3(0f, 0f, -10f)), ("Bruno", Place + new Vector3(0.5f, 0f, -10f)));
        Play.LevelNotice.ShowText(Play.LevelNotice.Tr(StyleSamples.HostDecidesKey));
        Play.LevelNotice.GetNode<Timer>("HideTimer").Stop();
        Play.Performance!.Visible = true;
        var counter = _main.GetNode<FpsCounter>("FpsCounter");
        counter.Visible = true;
        Marks.Show(MarkKind.Threat, Place + new Vector3(2f, 0f, 9f), 1000);
        Marks.Show(MarkKind.Threat, Place + new Vector3(-9f, 0f, 1f), 1000);
        Marks.Show(MarkKind.Blow, Place + Vector3.Back, 1000);
        await Frames(2);
        var hud = _screen.GetTree().GetNodesInGroup(OffscreenMarks.HudGroup).OfType<Control>().Where(box => box.IsVisibleInTree()).ToList();
        // SNZ-379: anche la riga delle abilità è un riquadro dell'HUD (nella scena di prova la classe vale: SNZ-384).
        Expect(hud.Count == 6, $"i riquadri dell'HUD a schermo sono {hud.Count}: {string.Join(", ", hud.Select(box => box.Name))}");
        Expect(Enumerable.Range(0, 200).All(column => hud.All(box => !box.GetGlobalRect().HasPoint(new Vector2(column * Screen.X / 200f, Screen.Y / 2f)))), "un riquadro dell'HUD attraversa il centro");
        var (drawn, painter) = (0, Marks.GetNode<MarkPainter>("Painter"));
        painter.Draw += () => drawn++;
        var clear = 120f * Screen.Y / 1080f;
        var crosshair = new ScreenBox((Screen.X - clear) / 2f, (Screen.Y - clear) / 2f, clear, clear);
        var (looks, pitches) = (0, new[] { -65f, -40f, -12f, -4f, 0f, 20f, 45f });
        for (var yaw = -180f; yaw < 180f; yaw += 5f)
        {
            foreach (var pitch in pitches)
            {
                await Look(yaw, pitch, frames: 1);
                looks++;
                var boxes = Marks.Shown.Where(mark => mark.Kind != MarkKind.Blow).ToList();
                var blow = Marks.Shown.First(mark => mark.Kind == MarkKind.Blow);
                var wrong = boxes.Count < 3 ? "manca un segno"
                    : blow.Box.Width / 2f < (clear / 2f) + (4f * painter.ArcWidth) ? "l'arco entra nel cerchio del mirino"
                    : boxes.FirstOrDefault(mark => mark.Box.Overlaps(crosshair)) is { Text: not null } onAim ? $"{onAim} sta sul mirino"
                    : boxes.FirstOrDefault(mark => !mark.Box.IsInside(new ScreenBox(0f, 0f, Screen.X, Screen.Y))) is { Text: not null } outside ? $"{outside} esce dallo schermo"
                    : boxes.FirstOrDefault(mark => hud.Any(box => mark.Box.Overlaps(ToBox(box.GetGlobalRect())))) is { Box.Width: > 0f } onHud ? $"{onHud} sta su un riquadro dell'HUD"
                    : boxes.Any(mark => boxes.Any(other => other != mark && other.Box.Overlaps(mark.Box))) ? "due segni si coprono"
                    : null;
                Expect(wrong is null, $"{Screen}, con la camera a {yaw}°, {pitch}°: {wrong}");
            }
        }

        Expect(looks == 504 && drawn >= looks, $"guardate {looks} viste, disegnate {drawn}");
        Play.Performance.Visible = false;
        counter.Visible = false;
        Marks._Process(1000);
        _companions.Clear();
    }

    private async Task WithAScreenOpenThereAreNone()
    {
        var painter = Marks.GetNode<MarkPainter>("Painter");
        Expect(painter.MouseFilter == Control.MouseFilterEnum.Ignore && painter.FocusMode == Control.FocusModeEnum.None, "i segni prendono il mouse o il fuoco");
        Companions(("Aiko", Place + new Vector3(0f, 0f, -8f)));
        await Look(0f, -12f);
        foreach (var (name, key) in new[] { ("l'inventario", Key.I), ("il menu in partita", Key.Escape) })
        {
            var before = Marks.Visible && Marks.Shown.Count == 1;
            Tap(key);
            await Frames(3);
            var open = Marks.Visible || Marks.Shown.Count > 0;
            Tap(key);
            await Frames(3);
            Expect(before && !open && Marks.Visible && Marks.Shown.Count == 1, $"i segni si vedono prima: {before}, con {name} aperto: {open}, dopo: {Marks.Visible}");
        }
    }

    // Quattro giocatori, un avviso e un colpo: a regime non nasce niente, e costa poco.
    private async Task ItIsCheap()
    {
        var marks = Marks;
        Companions(("Aiko", Place + new Vector3(0f, 0f, -8f)), ("Bruno", Place + new Vector3(0.5f, 0f, 8f)), ("Carla", Place + new Vector3(0f, 0f, 8f)));
        Marks.Show(MarkKind.Threat, Place + new Vector3(0f, 0f, 9f), 1000);
        Marks.Show(MarkKind.Blow, Place + Vector3.Back, 1000);
        await Look(0f, -12f);
        for (var warm = 0; warm < 200; warm++)
        {
            marks._Process(0.001);
        }

        const int Times = 1000;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var since = Stopwatch.GetTimestamp();
        for (var i = 0; i < Times; i++)
        {
            marks._Process(0.001);
        }

        var spent = Stopwatch.GetElapsedTime(since).TotalMicroseconds / Times;
        var born = (double)(GC.GetAllocatedBytesForCurrentThread() - before) / Times;
        GD.Print($"[test-game] segni: {marks.Shown.Count} a schermo, {spent:0.0} µs e {born:0.0} byte a fotogramma");
        Expect(marks.Shown.Count == 5 && born < 1 && spent < 1000, $"con {marks.Shown.Count} segni un fotogramma costa {spent:0.0} µs e {born:0.0} byte");
        marks._Process(1000);
        _companions.Clear();
    }

    private static ScreenBox ToBox(Rect2 rect) => new(rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y);

    private bool IsFramed(Vector3 point) =>
        !Camera.IsPositionBehind(point) && new Rect2(Vector2.Zero, Screen).HasPoint(Camera.UnprojectPosition(point));

    private ShownMark Of(string name) =>
        Marks.Shown.FirstOrDefault(mark => mark.Who == _companions.FirstOrDefault(companion => companion.Name == name).CharacterId);

    private void Companions(params (string Name, Vector3 At)[] companions)
    {
        _companions.Clear();
        _companions.AddRange(companions.Select(companion => new CompanionInSight(Guid.NewGuid(), companion.Name, companion.At, 100, 100)));
    }

    private string Describe() => Marks.Shown.Count == 0
        ? "nessun segno"
        : string.Join("; ", Marks.Shown.Select(mark => $"{mark.Kind} «{mark.Text}» dal lato {mark.Side} a {mark.Bearing / Degree:0}° in {mark.Box.Center}"));

    // Il nemico di prova colpisce il personaggio per un punto, con le regole del danno.
    private void Hit()
    {
        var player = Play.PlayerCombat.Combatant!;
        player.Health.Restore(player.Health.Max);
        Damage.Deal(Play.Dummy!.Combatant!, player, 1, _main.Simulation!.Events.Publish);
    }

    private async Task MoveDummy(Vector3 to)
    {
        Play.Dummy!.GlobalPosition = to;
        await Physics(2);
    }

    private async Task Look(float yawDegrees, float pitchDegrees, int frames = 2)
    {
        Play.Player.GlobalPosition = Place;
        Camera.SetLook(yawDegrees * Degree, pitchDegrees * Degree);
        if (frames > 1)
        {
            await Physics(2);
        }

        // Il segnale arriva prima dei _Process dei nodi: con uno in più sono passati.
        await Frames(frames + 1);
    }

    private void Tap(Key key)
    {
        Push(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });
        Push(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = false });
    }

    private void Push(InputEvent inputEvent) => _screen.PushInput(inputEvent);

    private async Task Frames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await _screen.ToSignal(_screen.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private async Task Physics(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await _screen.ToSignal(_screen.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        await Frames(2);
    }

    private void Expect(bool isRight, string failure)
    {
        if (!isRight)
        {
            _failures.Add($"segni: {failure}");
        }
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
