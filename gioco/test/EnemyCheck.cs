using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Ai;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Enemies;
using Sanzen.Gameplay.Interactions;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 dei nemici (SNZ-21), dalla scena principale coi dati veri e i comandi di prova: ogni stadio di <c>specie.json</c> ha un
/// aspetto con le animazioni <c>idle</c>, <c>walk</c>, <c>attack</c> e <c>death</c>; due nemici girati dall'altra parte non si accorgono
/// di chi sta fermo alle loro spalle, ma lo sentono correre, si girano, lo vedono e lo inseguono, e l'altro lo avvisa; lo raggiungono,
/// preparano il colpo e gli tolgono vita; il personaggio li colpisce con l'attacco base finché il primo muore: fa l'animazione della
/// morte, dà l'esperienza e dopo un poco sparisce, lasciando il suo corpo col bottino (SNZ-214), che si fruga con E. Chi prepara un colpo alle spalle accende l'avviso fuori
/// schermo (SNZ-94). Poi (SNZ-175) chi attacca con lo spostamento (<c>lunge</c>) balza in avanti e colpisce, e chi si sposta di lato
/// quando si stacca lo schiva; le luci di un aspetto con <c>Glow</c> pulsano da vivo e si spengono alla morte. Poi (SNZ-223) chi ha le
/// tattiche schiva un colpo che vede arrivare, ma non due di fila, e due nemici vicini si dividono attorno al personaggio. Nessuna specie
/// scritta qui: si scelgono dai dati.
/// </summary>
public static class EnemyCheck
{
    private const int MostFrames = 900;

    // SNZ-204: l'istante del colpo della clip `attack` di ogni modello, da gioco/asset/ELENCO.md.
    private static readonly Dictionary<string, double> ClipStrike = new()
    {
        ["goblin"] = 0.567,
        ["goblin_veteran"] = 0.833,
        ["lantern_spider"] = 0.5,
        ["pit_grub"] = 0.467,
    };
    private static readonly Vector3 Start = new(-8f, 0f, 3.5f);

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("nemici: la prova non ha la cartella di prova");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        var main = mainScene.Instantiate<Main>();
        main.DebugCommandsOverride = true;
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            EveryStageHasItsAnimations(main, failures);
            await Fight(host, main, failures);
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static void EveryStageHasItsAnimations(Main main, List<string> failures)
    {
        foreach (var species in main.Simulation!.Content.Species.All)
        {
            foreach (var stage in species.Stages)
            {
                var look = GameScenes.Instantiate<Node3D>($"res://scenes/visual/{stage.Visual}.tscn");
                var player = look.GetNodeOrNull<AnimationPlayer>("Model/AnimationPlayer");
                // SNZ-40: il boss non ha «attack», ha le clip delle sue mosse (le controlla BossCheck).
                var clips = stage.Boss is null ? new[] { "idle", "walk", "attack", "death" } : ["idle", "walk", "death"];
                var missing = clips.Where(clip => player?.HasAnimation(clip) != true).ToList();
                if (missing.Count > 0)
                {
                    failures.Add($"nemici: {species.Id}/{stage.Id} ({stage.Visual}) non ha le animazioni {string.Join(", ", missing)}");
                }

                if (look.GetNodeOrNull<AnimationPlayer>("Glow") is { } glow && !(glow.HasAnimation("idle") && glow.HasAnimation("death")))
                {
                    failures.Add($"nemici: le luci di {stage.Visual} (Glow) non hanno idle e death");
                }

                look.Free();
            }
        }
    }

    private static async Task Fight(Node host, Main main, List<string> failures)
    {
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"nemici: {failure}");
            }
        }

        var content = main.Simulation!.Content;
        var characterClass = content.Classes.All.Where(definition => CombatCheck.IsMelee(content, definition)).OrderBy(definition => definition.ShowsWeapon).First();
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var characterId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-21", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(characterId, new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, characterClass.Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", Start.X, Start.Y, Start.Z))).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is not { } hero)
        {
            Expect(false, "con «Continua» la scena di prova non ha il personaggio che combatte");
            return;
        }

        play.Player.PutBack(Start);
        play.Camera.SetLook(0f, 0f); // verso −Z, dove compaiono
        await Physics(host, 2);
        // In fila fra il muro a ovest e la roccia di test_area (da x −6 a −4, z da −5 a −3), che non devono coprirli.
        var born = play.Enemies.SpawnEveryStage(Start + new Vector3(-1.6f, 0f, 0f), 0f, 8f, 1.5f);
        await Physics(host, 2);
        var enemies = play.Enemies.Enemies.ToList();
        foreach (var enemy in enemies)
        {
            enemy.Patrol = []; // fermi: chi fa la pattuglia girandosi potrebbe vederlo
        }

        var stages = content.Species.All.Sum(species => species.Stages.Count(stage => stage.Boss is null)); // il boss no (SNZ-40)
        Expect(born == stages && enemies.Count == stages, $"il comando di prova fa nascere {born} nemici, e ne pensano {enemies.Count}, attesi {stages}");
        if (enemies.Count < 2)
        {
            return;
        }

        foreach (var enemy in enemies)
        {
            Expect(enemy.GlobalPosition.DistanceTo(Start) is > 7f and < 12f && enemy.IsDeciding, $"{enemy.Species.Id}/{enemy.Stage.Id} nasce in {enemy.GlobalPosition}, a {enemy.GlobalPosition.DistanceTo(Start):0.0} m");
        }

        // Fermo alle loro spalle non lo sente e non lo vede nessuno.
        await Physics(host, 60);
        Expect(enemies.All(enemy => enemy.Memory.Mode is AiMode.Idle or AiMode.Patrol), $"chi sta fermo alle spalle è notato: {Modes(enemies)}");

        // Correndo si fa sentire: si girano, lo vedono, lo inseguono; anche chi è stato solo avvisato.
        var heard = false;
        for (var frame = 0; frame < 40; frame++)
        {
            play.Player.GlobalPosition += new Vector3(0.16f, 0f, 0f) * (frame % 20 < 10 ? 1f : -1f);
            await Physics(host, 1);
            heard |= enemies.Any(enemy => enemy.Memory.Mode == AiMode.Alert);
        }

        Expect(heard, $"correndo nessuno si mette in allerta: {Modes(enemies)}");
        for (var frame = 0; frame < 240 && !enemies.All(enemy => enemy.Memory.Mode == AiMode.Chase); frame++)
        {
            await Physics(host, 1);
        }

        Expect(enemies.All(enemy => enemy.Memory.Mode == AiMode.Chase && enemy.Memory.Target == hero.Id), $"dopo il rumore non lo inseguono tutti: {Modes(enemies)}");

        // Lo raggiungono, preparano il colpo e lo colpiscono; la camera guarda dall'altra parte, e l'avviso dice chi sta per colpire (SNZ-94).
        play.Camera.SetLook(Mathf.Pi, 0f);
        await Physics(host, 2);
        var early = play.Marks.Shown.Count(mark => mark.Kind == MarkKind.Threat);
        var full = hero.Health.Max;
        var windup = false;
        List<(Enemy Enemy, double Position, double Expected)>? hitAt = null; // chi era in clip al primo colpo preso, e a che punto
        var behind = new Dictionary<Enemy, bool>(); // chi ha preparato un colpo alle spalle della camera, e se ha visto il segno
        for (var frame = 0; frame < MostFrames && hero.Health.Current == full; frame++)
        {
            await Physics(host, 1);
            windup |= enemies.Any(enemy => enemy.IsWindingUp && enemy.Animation?.CurrentAnimation == "attack");
            if (hitAt is null && hero.Health.Current < full)
            {
                // SNZ-204: chi lo ha colpito sta dentro la sua clip, e la clip ha già raggiunto l'istante del colpo (ELENCO), entro un fotogramma.
                hitAt = enemies.Where(enemy => enemy.Animation?.CurrentAnimation == "attack" && ClipStrike.ContainsKey(enemy.Stage.Visual))
                    .Select(enemy => (Enemy: enemy, Position: enemy.Animation!.CurrentAnimationPosition, Expected: ClipStrike[enemy.Stage.Visual]))
                    .ToList();
            }
            // Chi prepara il colpo alle spalle della camera deve avere il segno; chi arriva fra la camera e il personaggio si vede, e non lo ha.
            var threat = play.Marks.Shown.Any(mark => mark.Kind == MarkKind.Threat);
            foreach (var enemy in enemies.Where(enemy => enemy.IsWindingUp && IsBehindCamera(play, enemy)))
            {
                behind[enemy] = behind.GetValueOrDefault(enemy) || threat;
            }
        }

        var unwarned = behind.Where(pair => !pair.Value).Select(pair => $"{pair.Key.Species.Id}/{pair.Key.Stage.Id}").ToList();
        Expect(early == 0 && unwarned.Count == 0, $"preparando il colpo alle spalle non c'è l'avviso «sta per colpire» (prima {early}, senza: {string.Join(", ", unwarned)})");

        Expect(hitAt is { Count: > 0 } && hitAt.Any(each => each.Position >= each.Expected - (1.0 / 60)),
            $"la vita cala prima dell'istante del colpo della clip: {string.Join(", ", (hitAt ?? []).Select(each => $"{each.Enemy.Stage.Id} a {each.Position:0.000} s, colpo a {each.Expected:0.000} s"))}");
        Expect(hero.Health.Current < full, $"raggiunto, nessuno gli toglie vita ({hero.Health.Current}/{full}); dove sono: {string.Join(", ", enemies.Select(enemy => $"{enemy.GlobalPosition.DistanceTo(play.Player.GlobalPosition):0.0} m"))}");
        Expect(windup && enemies.Any(enemy => enemy.AttacksShown > 0),
            $"il colpo arriva senza il gesto che lo prepara: {string.Join(", ", enemies.Select(enemy => $"{enemy.Stage.Id} gesti {enemy.AttacksShown}, {enemy.Animation?.CurrentAnimation}, prepara {enemy.IsWindingUp}"))}");
        hero.Protect(1000); // da qui conta solo chi muore per primo

        // Il personaggio colpisce il primo finché muore.
        var target = enemies[0];
        var progress = main.Simulation.State.Progression.ProgressOf(characterId);
        var items = Items(play);
        for (var blow = 0; blow < 60 && !target.Combatant.Health.IsDead; blow++)
        {
            var way = target.GlobalPosition - play.Player.GlobalPosition;
            if (way.Length() > 1.4f)
            {
                play.Player.PutBack(target.GlobalPosition - (way.Normalized() * 1.2f));
            }

            way = target.GlobalPosition - play.Player.GlobalPosition;
            play.Camera.SetLook(Mathf.Atan2(-way.X, -way.Z), 0f);
            await Physics(host, 3);
            main.Simulation.Tick(new SimTick(0, 5)); // le ricariche
            play.PlayerCombat.Attack();
            await Physics(host, 30);
        }

        Expect(target.Combatant.Health.IsDead && target.HitFlash.Hits > 0, $"colpito, il nemico non muore ({target.Combatant.Health.Current}/{target.Combatant.Health.Max}) o non lampeggia ({target.HitFlash.Hits})");
        await Physics(host, 10);
        Expect(target.IsDying && target.Animation?.CurrentAnimation == "death", $"morto, non fa l'animazione della morte ({target.Animation?.CurrentAnimation})");
        Expect(!play.Enemies.Enemies.Contains(target), "morto, pensa ancora");
        Expect(Items(play) == items, $"morto, sparge il bottino a terra ({items} pile a terra prima, {Items(play)} dopo)");
        Expect(main.Simulation.State.Progression.ProgressOf(characterId) == progress, "morto, cambia la crescita del personaggio (SNZ-348: niente esperienza)");
        await EnemyCorpse(host, main, play, store, campaign.CampaignId, target, Expect);

        // SNZ-175: via gli altri, e senza la protezione; poi il balzo e le luci.
        // SNZ-214: senza bottino il nemico non lascia il corpo, e sparisce dopo l'animazione della morte.
        play.Enemies.Roll = () => 1;
        var bodies = Corpses(play).Count;
        foreach (var enemy in play.Enemies.Enemies.ToList())
        {
            enemy.Roll = () => 1; // non schiva (SNZ-223)
            Damage.Deal(hero, enemy.Combatant, enemy.Combatant.Health.Current, main.Simulation.Events.Publish);
        }

        await Physics(host, 200);
        Expect(Corpses(play).Count == bodies && play.Enemies.Enemies.Count == 0, $"senza bottino resta un corpo ({bodies} prima, {Corpses(play).Count} dopo)");
        play.Enemies.Roll = null;
        hero.Tick(1000);
        await Leap(host, main, play, hero, Expect);
        await Glow(host, main, play, hero, Expect);
        await Dodge(host, main, play, hero, Expect);
        await Split(host, main, play, hero, Expect);
        await Wounded(host, main, play, hero, Expect);
    }

    // SNZ-214: il nemico ucciso lascia il suo corpo col bottino, che non si vede finché lui fa l'animazione della morte; poi resta a terra nella
    // posa della morte, salvato. Accanto, l'invito dice «Fruga ‹specie›» ed E apre la sua lista; preso tutto, il bottino è nello zaino e il
    // corpo sparisce sfumando, anche dalla partita salvata.
    private static async Task EnemyCorpse(Node host, Main main, TestPlay play, CampaignStore store, Guid campaignId, Enemy target, Action<bool, string> expect)
    {
        var enemyId = target.Combatant.Id;
        var corpse = Corpses(play).SingleOrDefault(each => each.Look.CharacterId == enemyId);
        expect(corpse is not null && corpse.IsEnemy && !corpse.Visible && corpse.Items.Count > 0 && GodotObject.IsInstanceValid(target) && target.IsInsideTree(),
            $"morto, non lascia il corpo col bottino, nascosto mentre muore ({Corpses(play).Count} corpi, bottino {corpse?.Items.Count}, visibile {corpse?.Visible})");
        var saved = store.Load(campaignId);
        var kept = saved.IsSuccess ? Sanzen.Core.Save.Corpses.Of(saved.Value).SingleOrDefault(each => each.CharacterId == enemyId) : null;
        expect(kept?.Enemy is { } kind && kind.Species == target.Species.Id && kind.Stage == target.Stage.Id && kept.Items.Count == corpse?.Items.Count,
            $"il corpo del nemico non è nella partita salvata ({(saved.IsSuccess ? Sanzen.Core.Save.Corpses.Of(saved.Value).Count : -1)} corpi)");
        for (var frame = 0; frame < 400 && GodotObject.IsInstanceValid(target) && target.IsInsideTree(); frame++)
        {
            await Physics(host, 1);
        }

        await Physics(host, 2);
        expect(!GodotObject.IsInstanceValid(target) || !target.IsInsideTree(), "dopo l'animazione della morte il nemico non sparisce");
        if (corpse is null || !GodotObject.IsInstanceValid(corpse))
        {
            expect(false, "il corpo del nemico non c'è più");
            return;
        }

        var pose = corpse.EnemyAnimation;
        expect(corpse.Visible && pose is not null && pose.AssignedAnimation == "death" && !pose.IsPlaying() && pose.CurrentAnimationPosition >= pose.CurrentAnimationLength - 0.01,
            $"sparito il nemico, il corpo non si vede a terra nella posa della morte (visibile {corpse.Visible}, {pose?.AssignedAnimation} a {pose?.CurrentAnimationPosition:0.00} di {pose?.CurrentAnimationLength:0.00} s)");

        // Accanto al corpo: l'invito, ed E apre la sua lista.
        var match = play.GetNode<Sanzen.Net.MatchSync>("Match");
        var items = match.Items!;
        var inMemory = play.Play!.Carried!;
        play.Player.PutBack(corpse.GlobalPosition + new Vector3(0.6f, 0.05f, 0f));
        await Physics(host, 3);
        var speciesName = TranslationServer.Translate(Sanzen.Core.Data.Localization.ContentTextKeys.NameKey("species", target.Species.Id.Value)).ToString();
        var text = Sanzen.Core.Data.Localization.TextTemplate.Fill(TranslationServer.Translate("interaction.enemy_corpse").ToString(), new Dictionary<string, string> { ["name"] = speciesName });
        var (invite, shown) = Invite(play);
        expect(invite is not null && shown == text && !text.Contains("interaction.", StringComparison.Ordinal) && !text.Contains("species.", StringComparison.Ordinal),
            $"accanto al corpo del nemico l'invito è «{shown}», atteso «{text}»");
        var reach = items.CorpsesInReach();
        await PressInteract(host);
        var screen = main.Inventory!;
        expect(screen.Visible && reach.Count == 1 && reach[0].Name == speciesName && screen.Loot.Visible && screen.Loot.Grid.Tiles.Count == reach[0].Items.Count,
            $"E accanto al corpo del nemico non apre la sua griglia ({(screen.Visible ? "aperta" : "chiusa")}, {screen.Loot.Grid.Tiles.Count} pile, {reach.Count} corpi a portata)");
        var title = Sanzen.Core.Data.Localization.TextTemplate.Fill(TranslationServer.Translate("inventory.enemy_corpse").ToString(), new Dictionary<string, string> { ["name"] = speciesName });
        expect(screen.CorpseTitles.SequenceEqual([title]) && !title.Contains("inventory.", StringComparison.Ordinal) && !title.StartsWith("Il corpo di", StringComparison.Ordinal) && !title.StartsWith("The body of", StringComparison.Ordinal),
            $"il titolo della lista del corpo del nemico è «{string.Join("», «", screen.CorpseTitles)}», atteso «{title}»");
        screen.Toggle();

        // Preso tutto: il bottino nello zaino, il corpo sparisce sfumando, anche dalla partita salvata.
        var loot = corpse.Items.Sum(pile => pile.Quantity);
        var coins = corpse.Items[0].ItemId;
        var before = inMemory.Inventory.Slots.Where(pile => pile?.ItemId == coins).Sum(pile => pile!.Quantity);
        var answers = new List<string?>();
        items.Answered += answers.Add;
        items.TakeFromCorpse(reach[0].Id, null);
        await Physics(host, 3);
        items.Answered -= answers.Add;
        var after = inMemory.Inventory.Slots.Where(pile => pile?.ItemId == coins).Sum(pile => pile!.Quantity);
        var fading = Corpses(play).SingleOrDefault(each => each.Look.CharacterId == enemyId);
        expect(answers.SequenceEqual([null]) && after > before && fading is { IsFading: true } && items.CorpsesInReach().Count == 0,
            $"preso tutto: risposte {string.Join(", ", answers)}, {coins} {before} -> {after} su {loot}, il corpo {(fading is null ? "non c'è" : fading.IsFading ? "sfuma" : "resta")}");
        var looted = store.Load(campaignId);
        expect(looted.IsSuccess && Sanzen.Core.Save.Corpses.Of(looted.Value).All(each => each.CharacterId != enemyId), "svuotato, il corpo del nemico resta nella partita salvata");
        for (var frame = 0; frame < 200 && Corpses(play).Any(each => each.Look.CharacterId == enemyId); frame++)
        {
            await Physics(host, 1);
        }

        expect(Corpses(play).All(each => each.Look.CharacterId != enemyId), $"svuotato, il corpo del nemico non sparisce dopo {main.Simulation!.Content.Parameters.Enemies.FadeSeconds} s");
    }

    // L'invito che c'è adesso, fra tutti quelli della partita, e il suo testo; uno solo alla volta.
    private static (InteractionInvite? Invite, string Text) Invite(TestPlay play)
    {
        var invites = play.FindChildren("*", nameof(CanvasLayer), true, false).OfType<InteractionInvite>().ToList();
        invites.ForEach(invite => invite.Refresh());
        var chosen = invites.Where(invite => invite.Chosen is not null && invite.Label.Visible).ToList();
        return chosen.Count == 1 ? (chosen[0], chosen[0].Label.Text) : (null, $"{chosen.Count} inviti: {string.Join(" | ", chosen.Select(invite => invite.Label.Text))}");
    }

    private static async Task PressInteract(Node host)
    {
        Input.ActionPress(InteractionInvite.Action);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        Input.ActionRelease(InteractionInvite.Action);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private static List<Corpse> Corpses(TestPlay play) => [.. play.GetNode<Node>("Match").FindChildren("*", nameof(Node3D), true, false).OfType<Corpse>()];

    // SNZ-223: chi ha le tattiche, col suo attacco che si ricarica, vede arrivare il colpo del personaggio e lo schiva, all'indietro: la vita
    // resta, si vede il velo e si allontana. Subito dopo, nel suo tempo di recupero, il colpo lo prende: non schiva di continuo.
    private static async Task Dodge(Node host, Main main, TestPlay play, Combatant hero, Action<bool, string> expect)
    {
        var content = main.Simulation!.Content;
        var (species, stage) = content.Species.All.SelectMany(each => each.Stages.Select(one => (each, one))).First(pair => pair.one.Tactics is { DodgeChance: > 0 });
        var name = $"{species.Id}/{stage.Id}";
        var tactics = stage.Tactics!;
        play.Player.PutBack(Start);
        hero.Protect(1000);
        await Physics(host, 2);
        var foe = play.Enemies.Spawn!(Enemy.DetailOf(species.Id, stage.Id, Guid.NewGuid()), Start + new Vector3(0f, 0f, -1.3f), Mathf.Pi);
        if (foe is null)
        {
            expect(false, $"{name} non nasce");
            return;
        }

        foe.Patrol = [];
        foe.Roll = () => 0; // schiva sempre, all'indietro
        foe.Combatant.Abilities.StartCooldown(stage.Abilities[0], 1000);
        var (health, veils) = (foe.Combatant.Health.Current, foe.HitFlash.Dodges);
        var from = await Swing(host, main, play, foe);
        await Physics(host, (int)(tactics.DodgeSeconds * Engine.PhysicsTicksPerSecond) + 10);
        var away = ((foe.GlobalPosition - from) with { Y = 0f }).Length();
        GD.Print($"[test-game] {name} schiva: {foe.DodgesMade} schivate, si sposta di {away:0.00} m, vita {foe.Combatant.Health.Current}/{health}");
        expect(foe.DodgesMade == 1 && foe.Combatant.Health.Current == health && foe.HitFlash.Dodges == veils + 1 && away > tactics.DodgeMetres * 0.6,
            $"{name}: il colpo annunciato non è schivato ({foe.DodgesMade} schivate, vita {foe.Combatant.Health.Current}/{health}, veli {foe.HitFlash.Dodges - veils}, spostato di {away:0.00} m)");

        // Di nuovo, subito: nel tempo di recupero il colpo lo prende.
        await Swing(host, main, play, foe);
        await Physics(host, 10);
        expect(foe.DodgesMade == 1 && foe.Combatant.Health.Current < health,
            $"{name}: schiva di continuo ({foe.DodgesMade} schivate, vita {foe.Combatant.Health.Current}/{health})");
        foe.Roll = () => 1;
        Damage.Deal(hero, foe.Combatant, foe.Combatant.Health.Current, main.Simulation.Events.Publish);
        await Physics(host, 200);
    }

    // Il nemico davanti al personaggio, girato verso di lui, e il colpo: dove stava il nemico quando è partito.
    private static async Task<Vector3> Swing(Node host, Main main, TestPlay play, Enemy foe)
    {
        play.Player.PutBack(Start);
        foe.GlobalPosition = Start + new Vector3(0f, 0f, -1.3f);
        foe.Rotation = new Vector3(0f, Mathf.Pi, 0f);
        play.Camera.SetLook(0f, 0f);
        await Physics(host, 3);
        main.Simulation!.Tick(new SimTick(0, 5)); // la ricarica del personaggio; il recupero della schivata no, è del nemico
        var from = foe.GlobalPosition;
        play.PlayerCombat.Attack();
        return from;
    }

    // SNZ-223: due nemici vicini davanti al personaggio, col loro attacco che si ricarica, non gli stanno davanti ammassati: gli girano attorno da
    // parti opposte.
    private static async Task Split(Node host, Main main, TestPlay play, Combatant hero, Action<bool, string> expect)
    {
        var content = main.Simulation!.Content;
        var (species, stage) = content.Species.All.SelectMany(each => each.Stages.Select(one => (each, one))).First(pair => pair.one.Tactics is not null);
        play.Player.PutBack(Start);
        play.Camera.SetLook(0f, 0f);
        hero.Protect(1000);
        await Physics(host, 2);
        var pair = new List<Enemy>();
        foreach (var x in new[] { -0.4f, 0.4f })
        {
            if (play.Enemies.Spawn!(Enemy.DetailOf(species.Id, stage.Id, Guid.NewGuid()), Start + new Vector3(x, 0f, -3f), Mathf.Pi) is { } foe)
            {
                foe.Patrol = [];
                foe.Roll = () => 1;
                foe.Combatant.Abilities.StartCooldown(stage.Abilities[0], 1000);
                pair.Add(foe);
            }
        }

        if (pair.Count != 2)
        {
            expect(false, $"{species.Id}/{stage.Id}: i due nemici non nascono");
            return;
        }

        var apart = 0f;
        for (var frame = 0; frame < 360; frame++)
        {
            await Physics(host, 1);
            var (a, b) = (pair[0].GlobalPosition - play.Player.GlobalPosition, pair[1].GlobalPosition - play.Player.GlobalPosition);
            apart = Mathf.Max(apart, Mathf.RadToDeg(Mathf.Abs(Mathf.Wrap(Mathf.Atan2(-a.X, -a.Z) - Mathf.Atan2(-b.X, -b.Z), -Mathf.Pi, Mathf.Pi))));
        }

        GD.Print($"[test-game] {species.Id}/{stage.Id} in due: {apart:0}° l'uno dall'altro attorno al personaggio, {Modes(pair)}");
        expect(pair.All(foe => foe.Memory.Mode == AiMode.Chase) && apart >= 90f,
            $"{species.Id}/{stage.Id}: in due restano insieme davanti al personaggio ({apart:0}° l'uno dall'altro, {Modes(pair)})");
        foreach (var foe in pair)
        {
            Damage.Deal(hero, foe.Combatant, foe.Combatant.Health.Current, main.Simulation.Events.Publish);
        }

        await Physics(host, 200);
    }

    // SNZ-239: un nemico con poca vita non fugge per sempre: a 4 m dal personaggio, ferito quasi a morte e deciso a ritirarsi, entro pochi secondi
    // torna ad attaccarlo (il suo attacco parte, e si ricarica).
    private static async Task Wounded(Node host, Main main, TestPlay play, Combatant hero, Action<bool, string> expect)
    {
        var content = main.Simulation!.Content;
        var (species, stage) = content.Species.All.SelectMany(each => each.Stages.Select(one => (each, one))).First(pair => pair.one.Tactics is { RetreatHealthShare: > 0 });
        var name = $"{species.Id}/{stage.Id}";
        play.Player.PutBack(Start);
        play.Camera.SetLook(0f, 0f);
        hero.Protect(1000);
        await Physics(host, 2);
        var foe = play.Enemies.Spawn!(Enemy.DetailOf(species.Id, stage.Id, Guid.NewGuid()), Start + new Vector3(0f, 0f, -4f), Mathf.Pi);
        if (foe is null)
        {
            expect(false, $"{name} non nasce");
            return;
        }

        foe.Patrol = [];
        foe.Roll = () => 1;
        Damage.Deal(hero, foe.Combatant, foe.Combatant.Health.Current - 1, main.Simulation.Events.Publish);
        foe.Roll = () => 0; // se può scegliere di ritirarsi, si ritira
        var attackedAt = -1.0;
        for (var frame = 0; frame < 15 * Engine.PhysicsTicksPerSecond && attackedAt < 0; frame++)
        {
            await Physics(host, 1);
            attackedAt = foe.Combatant.Abilities.IsReady(stage.Abilities[0]) ? -1.0 : (double)frame / Engine.PhysicsTicksPerSecond;
        }

        GD.Print($"[test-game] {name} con {foe.Combatant.Health.Current}/{foe.Combatant.Health.Max} di vita: attacca dopo {attackedAt:0.0} s");
        expect(attackedAt is >= 0 and <= 10, $"{name}: con poca vita non torna ad attaccare (vita {foe.Combatant.Health.Current}/{foe.Combatant.Health.Max}, {Modes([foe])})");
        foe.Roll = () => 1;
        Damage.Deal(hero, foe.Combatant, foe.Combatant.Health.Current, main.Simulation.Events.Publish);
        await Physics(host, 200);
    }

    // Chi attacca con lo spostamento: a 3,2 m davanti al personaggio, girato verso di lui, lo vede, balza e lo morde; la seconda volta il
    // personaggio si sposta di lato quando si stacca, e il morso va a vuoto dove puntava.
    private static async Task Leap(Node host, Main main, TestPlay play, Combatant hero, Action<bool, string> expect)
    {
        var content = main.Simulation!.Content;
        var leapers = content.Species.All.SelectMany(species => species.Stages.Select(stage => (species, stage)))
            .Where(pair => content.Abilities.Get(pair.stage.Abilities[0]).Lunge is not null).ToList();
        expect(leapers.Count > 0, "nei dati nessun attacco ha lo spostamento (lunge)");
        foreach (var (species, stage) in leapers)
        {
            var name = $"{species.Id}/{stage.Id}";
            var lunge = content.Abilities.Get(stage.Abilities[0]).Lunge!;
            play.Player.PutBack(Start);
            await Physics(host, 2);
            var leaper = play.Enemies.Spawn!(Enemy.DetailOf(species.Id, stage.Id, Guid.NewGuid()), Start + new Vector3(0f, 0f, -3.2f), Mathf.Pi);
            if (leaper is null)
            {
                expect(false, $"{name} non nasce");
                continue;
            }

            leaper.Patrol = [];
            leaper.Roll = () => 1; // non schiva il colpo che lo toglie di mezzo (SNZ-223)
            hero.Health.Restore(hero.Health.Max);
            var health = hero.Health.Current;
            // La camera guarda dall'altra parte (verso +Z): chi balza prepara il colpo alle sue spalle, oltre la portata del morso ma entro
            // quella che conta il balzo, e ha il segno «sta per colpire» (SNZ-94) per l'istante del colpo della sua abilità.
            play.Camera.SetLook(Mathf.Pi, 0f);
            await Physics(host, 2);
            var behind = IsBehindCamera(play, leaper);
            var (from, at, way, warned) = await Attack(host, play, leaper, null);
            expect(way > lunge.MetresAt(lunge.EndSeconds) * 0.6 && hero.Health.Current < health,
                $"{name} non balza addosso al personaggio: dal gesto al colpo fa {way:0.00} m (da {from} a {at}), vita {hero.Health.Current}/{health}");
            expect(behind && warned, $"{name} prepara il balzo alle spalle della camera ({behind}) senza l'avviso «sta per colpire» ({warned})");

            GD.Print($"[test-game] {name} balza di {way:0.00} m dal gesto al morso, vita {hero.Health.Current}/{health}");

            // Di nuovo, e il personaggio si sposta di lato al distacco.
            leaper.Combatant.Tick(10);
            play.Player.PutBack(Start);
            leaper.GlobalPosition = Start + new Vector3(0f, 0f, -3.2f);
            hero.Health.Restore(hero.Health.Max);
            await Physics(host, 2);
            var aside = Start + new Vector3(2.5f, 0f, 0f);
            (from, at, _, _) = await Attack(host, play, leaper, () => play.Player.PutBack(aside));
            await Physics(host, 30);
            GD.Print($"[test-game] {name} schivato di lato: vita {hero.Health.Current}/{hero.Health.Max}, di lato {Mathf.Abs(at.X - from.X):0.00} m");
            expect(hero.Health.Current == hero.Health.Max && Mathf.Abs(at.X - from.X) < 0.5f,
                $"{name}: spostato di lato al distacco, il morso lo prende ({hero.Health.Current}/{hero.Health.Max}) o lo segue (da {from} a {at})");
            Damage.Deal(hero, leaper.Combatant, leaper.Combatant.Health.Current, main.Simulation.Events.Publish);
            await Physics(host, 200);
        }
    }

    // Aspetta un attacco intero di chi balza: dove stava al gesto, dove sta al colpo, quanta strada ha fatto e se mentre lo preparava c'era
    // il segno «sta per colpire»; al distacco fa ciò che si chiede.
    private static async Task<(Vector3 From, Vector3 At, float Way, bool Warned)> Attack(Node host, TestPlay play, Enemy leaper, Action? atTakeoff)
    {
        var from = leaper.GlobalPosition;
        var (lunging, struck, warned) = (false, false, false);
        for (var frame = 0; frame < 400 && !struck; frame++)
        {
            await Physics(host, 1);
            if (!leaper.IsWindingUp && !lunging)
            {
                from = leaper.GlobalPosition;
                continue;
            }

            warned |= leaper.IsWindingUp && play.Marks.Shown.Any(mark => mark.Kind == MarkKind.Threat);
            if (leaper.IsLunging && !lunging)
            {
                lunging = true;
                atTakeoff?.Invoke();
            }

            struck = lunging && !leaper.IsWindingUp;
        }

        var at = leaper.GlobalPosition;
        return (from, at, ((at - from) with { Y = 0f }).Length(), warned);
    }

    // Se il nemico sta tutto dietro la camera, dai piedi alla testa: lì non si vede di sicuro, e l'avviso deve esserci.
    private static bool IsBehindCamera(TestPlay play, Enemy enemy) =>
        new[] { 0.1f, 1f, 1.7f }.All(height => play.Camera.IsPositionBehind(enemy.GlobalPosition + (Vector3.Up * height)));

    // Le luci di chi ne ha: accese da vivo, spente dopo l'animazione della morte.
    private static async Task Glow(Node host, Main main, TestPlay play, Combatant hero, Action<bool, string> expect)
    {
        var content = main.Simulation!.Content;
        foreach (var species in content.Species.All)
        {
            foreach (var stage in species.Stages)
            {
                var look = GameScenes.Instantiate<Node3D>($"res://scenes/visual/{stage.Visual}.tscn");
                var glows = look.GetNodeOrNull<AnimationPlayer>("Glow") is not null;
                look.Free();
                if (!glows)
                {
                    continue;
                }

                var enemy = play.Enemies.Spawn!(Enemy.DetailOf(species.Id, stage.Id, Guid.NewGuid()), Start + new Vector3(0f, 0f, -12f), 0f);
                if (enemy?.Glow is null)
                {
                    expect(false, $"{species.Id}/{stage.Id} non nasce con le sue luci");
                    continue;
                }

                var name = $"{species.Id}/{stage.Id}";
                enemy.Patrol = [];
                enemy.Roll = () => 1; // non schiva (SNZ-223)
                await Physics(host, 30);
                var alive = Lights(enemy);
                expect(enemy.Glow.IsPlaying() && alive > 0.1f, $"{name}: le luci non sono accese ({enemy.Glow.CurrentAnimation}, {Lights(enemy):0.00})");
                Damage.Deal(hero, enemy.Combatant, enemy.Combatant.Health.Current, main.Simulation.Events.Publish);
                await Physics(host, 2);
                var death = enemy.Glow.GetAnimation("death").Length;
                await Physics(host, (int)(death * Engine.PhysicsTicksPerSecond) + 20);
                GD.Print($"[test-game] {name}: le luci da vivo {alive:0.00}, dopo la morte {Lights(enemy):0.00}");
                expect(enemy.Glow.AssignedAnimation == "death" && Lights(enemy) < 0.01f, $"{name}: morto, le luci restano accese ({enemy.Glow.AssignedAnimation}, {Lights(enemy):0.00})");
                await Physics(host, 200);
            }
        }
    }

    // La luce più forte dell'aspetto: le luci vere e le superfici che fanno luce da sé.
    private static float Lights(Enemy enemy)
    {
        var visual = enemy.GetNode<Node>("Visual");
        var most = visual.FindChildren("*", nameof(Light3D), true, false).OfType<Light3D>().Select(light => light.LightEnergy).DefaultIfEmpty(0f).Max();
        foreach (var mesh in visual.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            for (var surface = 0; surface < mesh.GetSurfaceOverrideMaterialCount(); surface++)
            {
                if (mesh.GetSurfaceOverrideMaterial(surface) is StandardMaterial3D { EmissionEnabled: true } glowing)
                {
                    most = Mathf.Max(most, glowing.EmissionEnergyMultiplier);
                }
            }
        }

        return most;
    }

    private static int Items(TestPlay play) => play.GetNode<Node>("Match").FindChildren("*", nameof(Node3D), true, false).OfType<GroundItem>().Count();

    private static string Modes(IEnumerable<Enemy> enemies) => string.Join(", ", enemies.Select(enemy => $"{enemy.Stage.Id} {enemy.Memory.Mode}"));

    private static async Task Physics(Node host, int count)
    {
        for (var step = 0; step < count; step++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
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
