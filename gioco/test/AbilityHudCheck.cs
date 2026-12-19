using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Enemies;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 dell'HUD delle abilità e degli stati (SNZ-302, docs/ABILITA_CLASSE.md §7), nella corsa di test-interfaccia, dalla scena principale coi dati
/// veri; da soli decide questo PC. Per la classe che protegge (guerriero) e per quella che incocca (arciere): le due icone col tasto sotto (R e F; col
/// controller il dorsale più X e Y), una in ricarica con l'ombra e i secondi, l'arciere con la freccia di fuoco incoccata e il bordo del suo colore;
/// sopra un goblin in fiamme la fiamma e sopra uno congelato il fiocco, ognuno col suo arco; sotto la vita «protetto» quando un compagno protegge;
/// tenendo il dorsale le icone si ingrandiscono, con la stamina finita sono grigie. Mentre tutto si vede e la ricarica scende, 120 rinfreschi dell'HUD e
/// delle icone sopra i goblin non allocano (meno del tetto di un fotogramma di <see cref="CameraCheck"/>: il resto della partita alloca per conto suo).
/// Con la cartella delle catture, le fotografie per la persona. La classe e le abilità si scelgono dai registri.
/// </summary>
public static class AbilityHudCheck
{
    private const string Tag = "[test-interfaccia] abilità:";
    private static readonly Vector3 Start = new(-8f, 0f, 3.5f);

    // Le due misure dello schermo della card SNZ-379; l'ultima è quella di base, su cui la prova torna.
    private static readonly Vector2I[] Sizes = [new(1280, 720), new(1920, 1080)];

    // «Subito sopra»: fra il fondo della riga e la cima delle barre al più tanto, in px dello schermo di base.
    private const float MostGap = 32f;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene, Func<Node, string, Vector2I?, Task> take)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            return ["abilità: la prova non ha la cartella di prova"];
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        foreach (var archer in new[] { false, true })
        {
            DeleteDirectory(campaigns);
            var main = mainScene.Instantiate<Main>();
            main.DebugCommandsOverride = true;
            host.AddChild(main);
            await Frames(host, 1);
            try
            {
                Localization.SetLanguage("it", persist: false);
                await OneClass(host, main, archer, take, failures);
            }
            finally
            {
                Input.ActionRelease(PlayerCombat.ShoulderAction);
                host.RemoveChild(main);
                main.Free();
                DeleteDirectory(campaigns);
            }
        }

        return failures;
    }

    private static async Task OneClass(Node host, Main main, bool archer, Func<Node, string, Vector2I?, Task> take, List<string> failures)
    {
        var who = archer ? "arciere" : "guerriero";
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"abilità ({who}): {failure}");
            }
        }

        var content = main.Simulation!.Content;
        var shooting = content.Classes.All.FirstOrDefault(definition => definition.Abilities.Count == 2
            && definition.Abilities.All(ability => content.Abilities.Get(ability).Nocks));
        var guarding = content.Classes.All.FirstOrDefault(definition => definition.Guard is not null && definition.Abilities.Count == 2);
        if ((archer ? shooting : guarding) is not { } characterClass)
        {
            Expect(false, "i dati non hanno la classe con due abilità nei posti");
            return;
        }

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = UnlockedAbilities.Of(CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-302", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Ettore"), "Ettore", content.Races.All[0].Id, characterClass.Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", Start.X, Start.Y, Start.Z))).Value, content);
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Frames(host, 2);
        for (var i = 0; i < 600 && main.Loading.Covers; i++)
        {
            await Frames(host, 1);
        }

        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is not { } hero)
        {
            Expect(false, "con «Continua» la scena di prova non ha il personaggio che combatte");
            return;
        }

        var hud = play.Hud;
        play.Player.PutBack(Start);
        play.Camera.SetLook(0f, 0f); // verso −Z, dove nascono i goblin
        hero.Protect(1000);
        play.Player.Devices.KeyboardMouseUsed();
        await Frames(host, 3);

        // 1. Le due icone, col tasto sotto; il ripiego finché l'immagine non c'è. Dalla SNZ-351 i posti sono quattro: senza scelta alla gilda,
        // gli ultimi due (T e G) sono vuoti e non si vedono.
        var icons = hud.AbilityIcons;
        Expect(icons.Count == ClassDef.AbilitySlotCount && icons.Take(2).All(icon => icon.Frame.Visible && icon.Key.Visible && (icon.Picture.Texture is not null || icon.Fallback.Visible))
            && icons.Skip(2).All(icon => !icon.Frame.Visible && !icon.Key.Visible),
            "le due icone delle abilità non si vedono, o non hanno né l'immagine né il ripiego, o si vedono i posti vuoti");
        Expect(icons.Select(icon => icon.Key.Text).SequenceEqual(["R", "F", "T", "G"]), $"i tasti sotto le icone sono {string.Join(", ", icons.Select(icon => $"«{icon.Key.Text}»"))}: attesi R, F, T e G");
        var bars = hud.Bars.GetGlobalRect();

        // SNZ-379: le icone stanno in una riga subito sopra la barra della vita (e della stamina), allineate a sinistra con lei, e non coprono
        // niente dell'HUD, a 1280×720 e a 1920×1080.
        foreach (var size in Sizes)
        {
            await Resize(host, size);
            if (AboveBars(hud) is { } wrong)
            {
                Expect(false, $"a {size.X}×{size.Y} {wrong}");
            }
        }

        await Resize(host, Sizes[^1]);
        bars = hud.Bars.GetGlobalRect();

        // 2. La seconda in ricarica: l'ombra dal basso e i secondi che mancano.
        var second = characterClass.Abilities[1];
        var cooldown = content.Abilities.Get(second).CooldownSeconds;
        hero.Abilities.StartCooldown(second, cooldown);
        await Frames(host, 3);
        var waiting = icons[1];
        var shade = waiting.Shade.Value;
        GD.Print($"{Tag} {who}: ricarica di {second} {hero.Abilities.RemainingCooldown(second):0.0} s, «{waiting.Seconds.Text}», ombra {shade:0.00}");
        Expect(waiting.Seconds.Visible && waiting.Seconds.Text == ((int)Math.Ceiling(hero.Abilities.RemainingCooldown(second) - 1e-9)).ToString(System.Globalization.CultureInfo.InvariantCulture),
            $"in ricarica l'icona mostra «{waiting.Seconds.Text}» ({hero.Abilities.RemainingCooldown(second):0.0} s)");
        Expect(waiting.Shade.Visible && shade > 0.9f && !icons[0].Shade.Visible && !icons[0].Seconds.Visible, $"l'ombra della ricarica è {shade:0.00}, o c'è anche sull'altra");

        // 3. L'arciere incocca la prima: il bordo del suo colore.
        if (archer)
        {
            play.PlayerCombat.UseAbility(0);
            await Frames(host, 2);
            Expect(play.PlayerCombat.Nocked == characterClass.Abilities[0], "la freccia di fuoco non si incocca");
            Expect(icons[0].Frame.ThemeTypeVariation == "HudAbilityFire" && icons[1].Frame.ThemeTypeVariation == "HudAbility",
                $"con la freccia di fuoco incoccata i riquadri sono {icons[0].Frame.ThemeTypeVariation} e {icons[1].Frame.ThemeTypeVariation}");
        }

        // 4. Un goblin in fiamme e uno congelato: sopra di loro la fiamma e il fiocco, col loro arco.
        var species = content.Species.All[0];
        var stage = species.Stages[0];
        var foes = new List<Enemy>();
        foreach (var x in new[] { -1.6f, 1.6f })
        {
            if (play.Enemies.Spawn!(Enemy.DetailOf(species.Id, stage.Id, Guid.NewGuid()), Start + new Vector3(x, 0f, -6f), 0f) is { } foe)
            {
                (foe.Patrol, foe.Tactics) = ([], null);
                foes.Add(foe);
            }
        }

        if (foes.Count != 2)
        {
            Expect(false, $"{species.Id} non nasce");
            return;
        }

        foes[0].Combatant.Statuses.Burn(hero, 0, 5, 1, main.Simulation.Events.Publish);
        foes[1].Combatant.Statuses.Freeze(3, content.Parameters.Status);
        hero.Statuses.Shelter(foes[0].Combatant, 4); // un altro lo protegge: «protetto» sotto la vita
        await Frames(host, 6);
        var marks = play.Awareness!.Statuses;
        var kinds = marks.Select(mark => mark.Badge.Kind).ToList();
        GD.Print($"{Tag} {who}: sopra i goblin {string.Join(", ", marks.Select(mark => $"{mark.Badge.Kind} {mark.Badge.Fill:0.00} a ({mark.At.X:0},{mark.At.Y:0})"))}; "
            + $"sotto la vita {string.Join(", ", hud.OwnStatuses.Select(mark => mark.Badge.Kind))}");
        Expect(kinds.Contains(StatusBadgeKind.Burning) && kinds.Contains(StatusBadgeKind.Frozen) && marks.All(mark => mark.Badge.Fill is > 0.8 and <= 1),
            $"sopra i goblin ci sono {string.Join(", ", kinds)}: attese la fiamma e il fiocco, pieni");
        Expect(hud.OwnStatuses.Count == 1 && hud.OwnStatuses[0].Badge.Kind == StatusBadgeKind.Sheltered && hud.OwnStatuses[0].At.Y > bars.End.Y,
            "protetto da un compagno, sotto la vita non c'è l'icona «protetto»");
        await take(main, archer ? "hud-abilita-arciere" : "hud-abilita-guerriero", null);
        if (!archer)
        {
            // Le catture per la persona (SNZ-379): la riga sopra la vita alle due misure dello schermo.
            foreach (var size in Sizes)
            {
                await Resize(host, size);
                await take(main, $"hud-abilita-{size.X}x{size.Y}", size);
            }

            await Resize(host, Sizes[^1]);
        }

        // 5. Mentre tutto si vede e la ricarica scende, l'HUD e le icone sopra i goblin non allocano: 120 volte, come 120 fotogrammi a 60 al secondo
        //    (il testo dei secondi che cambia una volta al secondo sta sotto il tetto di un fotogramma).
        // Solo le parti di questa card: la vita, la stamina e il rombo dell'HUD hanno le loro prove.
        var awareness = play.Awareness!; // TestPlay.Awareness cerca il nodo per nome, e il nome alloca: si cerca una volta
        hud.RefreshAbilities();
        hud.RefreshOwnStatuses();
        awareness.Refresh();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 120; frame++)
        {
            hero.Abilities.Tick(1.0 / 60);
            hud.RefreshAbilities();
            hud.RefreshOwnStatuses();
            awareness.Refresh();
        }

        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        GD.Print($"{Tag} {who}: 120 rinfreschi dell'HUD e delle icone sopra i goblin allocano {bytes} byte («{waiting.Seconds.Text}» s)");
        Expect(bytes < CameraCheck.MaxFrameBytes, $"con le abilità e gli stati in vista 120 rinfreschi dell'HUD e delle icone allocano {bytes} byte");

        // 6. Col controller: il dorsale più il pulsante; tenendo il dorsale le icone si ingrandiscono.
        var small = icons[0].Frame.Size.X;
        play.Player.Devices.GamepadUsed();
        Input.ActionPress(PlayerCombat.ShoulderAction);
        play.PlayerCombat.Chord.Press();
        await Frames(host, 2);
        Expect(icons.Select(icon => icon.Key.Text).SequenceEqual(["LB+X", "LB+Y", "LB+A", "LB+B"]), $"col controller i tasti sono {string.Join(", ", icons.Select(icon => $"«{icon.Key.Text}»"))}: attesi LB+X, LB+Y, LB+A e LB+B");
        Expect(icons[0].Frame.Size.X > small, $"tenendo il dorsale le icone restano di {icons[0].Frame.Size.X} px");
        if (AboveBars(hud) is { } big)
        {
            Expect(false, $"tenendo il dorsale {big}");
        }

        if (!archer)
        {
            await take(main, "hud-abilita-controller", null);
        }

        play.PlayerCombat.Chord.Cancel();
        Input.ActionRelease(PlayerCombat.ShoulderAction);
        play.Player.Devices.KeyboardMouseUsed();
        await Frames(host, 2);
        Expect(Math.Abs(icons[0].Frame.Size.X - small) < 0.5f && icons[0].Key.Text == "R", "rilasciato il dorsale e tornati alla tastiera, le icone non tornano come prima");

        // SNZ-379: in fucina e in laboratorio la colonna delle barre non si vede (SNZ-253, Main), e con lei la riga delle abilità; tornano insieme.
        hud.Bars.Visible = false;
        await Frames(host, 2);
        Expect(!hud.Abilities.IsVisibleInTree(), "nascosta la barra della vita (fucina, laboratorio), la riga delle abilità si vede ancora");
        hud.Bars.Visible = true;
        await Frames(host, 2);
        Expect(hud.Abilities.IsVisibleInTree(), "tornata la barra della vita, la riga delle abilità non torna");

        // 7. Con la stamina finita le icone sono grigie.
        if (hero.Stamina is { } pool)
        {
            pool.Spend(pool.Current + 1);
            await Frames(host, 2);
            Expect(icons.Where(icon => icon.Definition is not null).All(icon => icon.Shown is { IsBlocked: true } && (icon.Picture.Modulate != Colors.White || icon.Fallback.Modulate != Colors.White)),
                "con la stamina finita le icone delle abilità non sono grigie");
            pool.Refill();
        }

        foreach (var foe in foes)
        {
            foe.Combatant.Statuses.Show(default);
        }

        await Frames(host, 2);
    }

    // Le icone in una riga subito sopra le barre, la prima allineata a sinistra con loro, i tasti dentro la riga, e la riga che non tocca altri
    // riquadri dell'HUD (il gruppo dei segni, OffscreenMarks.HudGroup) né il numero della vita; null se è così, se no che cosa non torna.
    private static string? AboveBars(CombatHud hud)
    {
        var bars = hud.Bars.GetGlobalRect();
        var row = hud.Abilities.GetGlobalRect();
        var frames = hud.AbilityIcons.Select(icon => icon.Frame.GetGlobalRect()).ToList();
        var keys = hud.AbilityIcons.Select(icon => icon.Key.GetGlobalRect()).ToList();
        if (Math.Abs(frames[0].Position.X - bars.Position.X) > 1f)
        {
            return $"la prima icona comincia a x {frames[0].Position.X:0} e la barra della vita a {bars.Position.X:0}: non sono allineate a sinistra";
        }

        if (frames.Any(frame => Math.Abs(frame.Position.Y - frames[0].Position.Y) > 0.5f) || frames.Zip(frames.Skip(1)).Any(pair => pair.Second.Position.X < pair.First.End.X))
        {
            return "le icone non sono in una riga";
        }

        if (frames.Any(frame => !row.Grow(0.5f).Encloses(frame)) || keys.Any(key => key.Position.Y < row.Position.Y - 0.5f || key.End.Y > row.End.Y + 0.5f))
        {
            return $"le icone o i tasti escono dalla riga {row}";
        }

        if (row.End.Y > bars.Position.Y + 0.5f || bars.Position.Y - row.End.Y > MostGap)
        {
            return $"la riga delle abilità finisce a y {row.End.Y:0} e la barra della vita comincia a {bars.Position.Y:0}: la riga non sta subito sopra";
        }

        var covered = hud.GetTree().GetNodesInGroup(OffscreenMarks.HudGroup).OfType<Control>().Append(hud.HealthLabel)
            .Where(box => box != hud.Abilities && box.IsVisibleInTree() && box.Size is { X: > 0f, Y: > 0f } && box.GetGlobalRect().Intersects(row))
            .Select(box => $"{box.Name} {box.GetGlobalRect()}")
            .ToList();
        return covered.Count > 0 ? $"la riga delle abilità {row} copre {string.Join(", ", covered)}" : null;
    }

    private static async Task Resize(Node host, Vector2I size)
    {
        host.GetWindow().Size = size;
        await Frames(host, 2);
        host.GetWindow().Size = size;
        await Frames(host, 2);
    }

    private static async Task Frames(Node host, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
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
