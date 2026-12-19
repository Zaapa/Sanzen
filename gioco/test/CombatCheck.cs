using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Models;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di T-018, dalla scena principale coi dati veri e la cartella di prova (<c>--saves-dir</c>): nella
/// scena di prova l'HUD mostra vita e pozioni (il tasto disattivato senza pozioni, e il tasto rapido non fa
/// niente); l'attacco base col pulsante del controller e col clic sinistro colpisce il nemico di prova davanti
/// al personaggio, che lampeggia, e non quello alle spalle; il colpo del nemico fa lampeggiare il personaggio;
/// la pozione cura della quantità dell'oggetto e se ne consuma una (anche nel salvataggio); il nemico a vita
/// zero muore, dà l'esperienza col solo evento <c>EnemyKilled</c> e sparisce dopo l'animazione. La classe e la
/// pozione si scelgono dai registri: nessun ID scritto qui.
/// </summary>
public static class CombatCheck
{
    private const string CampaignName = "Prova T-018";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add($"combattimento: la prova non ha la cartella di prova ({SaveLocation.SavesDirArgument}<cartella> dopo --)");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        var main = await Start(host, mainScene);
        try
        {
            Localization.SetLanguage("it", persist: false);
            await Fight(host, main, failures);
        }
        finally
        {
            Stop(host, main);
            DeleteDirectory(campaigns);
            Localization.SetLanguage("it", persist: false);
        }

        return failures;
    }

    private static async Task Fight(Node host, Main main, List<string> failures)
    {
        var content = main.Simulation!.Content;
        // Una classe che colpisce in mischia (il tiro lo prova Shots); senza un'arma in mano (SNZ-5), se c'è, perché si vedano i pugni e poi il
        // colpo con l'arma indossata.
        var characterClass = content.Classes.All.Where(definition => IsMelee(content, definition)).OrderBy(definition => definition.ShowsWeapon).FirstOrDefault();
        var potion = content.Items.All.FirstOrDefault(item => item.Kind == ItemKind.Potion && item.Heal > 0);
        if (characterClass is null || potion is null)
        {
            failures.Add("combattimento: i dati non hanno una classe con l'attacco base e una pozione che cura");
            return;
        }

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var characterId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), CampaignName, "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(characterId, new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, characterClass.Id, content.Jobs.All[0].Id, new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay testPlay
            || testPlay.PlayerCombat.Combatant is not { } player || testPlay.Dummy?.Combatant is not { } enemy || main.Inventory?.Carried is not { } carried)
        {
            failures.Add("combattimento: con «Continua» la scena di prova non ha il personaggio che combatte, il nemico di prova o l'inventario");
            return;
        }

        var hud = testPlay.Hud;
        var max = player.Health.Max;
        if (!hud.Visible || hud.HealthLabel.Text != $"{max}/{max}" || hud.QuickSlots.Any(slot => !slot.Disabled || slot.Icon is not null) || hud.QuickCounts.Any(count => count.Text.Length > 0))
        {
            failures.Add($"combattimento: senza pozioni l'HUD mostra «{hud.HealthLabel.Text}» e il rombo non è vuoto e spento, non «{max}/{max}»");
        }

        // L'attacco: il personaggio davanti al nemico di prova, con la camera che guarda verso di lui (−Z).
        var dummy = testPlay.Dummy!;
        var body = testPlay.Player;
        body.GlobalPosition = dummy.GlobalPosition + new Vector3(0f, 0f, 1.2f);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        await Look(host, testPlay, 0f);

        var full = enemy.Health.Current;
        var flashes = dummy.HitFlash.Hits;
        Push(host, new InputEventJoypadMotion { Axis = JoyAxis.TriggerRight, AxisValue = 1f });
        var afterButton = enemy.Health.Current;
        if (afterButton >= full)
        {
            failures.Add($"combattimento: col grilletto destro l'attacco non toglie vita al nemico davanti ({full} → {afterButton})");
        }

        var animator = body.GetNodeOrNull<CharacterAnimator>(CharacterAnimator.NodeName);
        if (characterClass.ShowsWeapon ? animator?.Motion?.Hit?.StartsWith(CharacterMotion.Attack, StringComparison.Ordinal) != true : animator?.Motion?.Hit != CharacterMotion.JabRight)
        {
            failures.Add($"combattimento: colpendo senza un'arma indossata il personaggio mostra «{animator?.Motion?.Hit}», non {(characterClass.ShowsWeapon ? "il colpo con l'arma della classe" : "il pugno destro")}");
        }

        // Il grilletto tenuto premuto non ripete il colpo; rilasciato e ripremuto sì.
        SkipCooldowns(main.Simulation);
        Push(host, new InputEventJoypadMotion { Axis = JoyAxis.TriggerRight, AxisValue = 0.9f });
        var held = enemy.Health.Current;
        Push(host, new InputEventJoypadMotion { Axis = JoyAxis.TriggerRight, AxisValue = 0f });
        Push(host, new InputEventJoypadMotion { Axis = JoyAxis.TriggerRight, AxisValue = 1f });
        if (held != afterButton || enemy.Health.Current >= held)
        {
            failures.Add($"combattimento: grilletto tenuto {afterButton} → {held}, rilasciato e ripremuto → {enemy.Health.Current}: atteso nessun colpo e poi un colpo");
        }

        afterButton = enemy.Health.Current;
        SkipCooldowns(main.Simulation);
        Push(host, new InputEventJoypadButton { ButtonIndex = JoyButton.X, Pressed = true });
        if (enemy.Health.Current != afterButton)
        {
            failures.Add("combattimento: il pulsante X attacca ancora (l'attacco è sul grilletto destro)");
        }

        // Il grilletto sinistro non attacca.
        afterButton = enemy.Health.Current;
        SkipCooldowns(main.Simulation);
        Push(host, new InputEventJoypadMotion { Axis = JoyAxis.TriggerLeft, AxisValue = 1f });
        Push(host, new InputEventJoypadMotion { Axis = JoyAxis.TriggerLeft, AxisValue = 0f });
        if (enemy.Health.Current != afterButton)
        {
            failures.Add("combattimento: il grilletto sinistro attacca (l'attacco è sul grilletto destro)");
        }

        failures.AddRange(await TriggerAcrossTheInventory(host, main, enemy));

        // Il segnale arriva col colpo: con un'arma quando la lama arriva, un poco dopo il clic (BlowShow, a tempo vero).
        var until = Time.GetTicksMsec() + 1500;
        while (characterClass.ShowsWeapon && dummy.HitFlash.Hits <= flashes && Time.GetTicksMsec() < until)
        {
            await Frames(host);
        }

        if (characterClass.ShowsWeapon ? dummy.HitFlash.Hits <= flashes : !dummy.HitFlash.IsFlashing)
        {
            failures.Add($"combattimento: il nemico colpito non mostra il segnale del colpo ({dummy.HitFlash.Hits - flashes} lampi)");
        }

        SkipCooldowns(main.Simulation);
        DamageNumbersCheck.Clear(testPlay);
        var beforeClick = enemy.Health.Current;
        Push(host, new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = host.GetViewport().GetVisibleRect().Size / 2 });
        var afterClick = enemy.Health.Current;
        if (afterClick >= afterButton)
        {
            failures.Add($"combattimento: col clic sinistro l'attacco non toglie vita al nemico davanti ({afterButton} → {afterClick})");
        }

        // SNZ-225: sopra il nemico compare il numero dei punti persi, del colore dei nemici, e in meno di un secondo sparisce.
        failures.AddRange(await DamageNumbersCheck.One(host, testPlay, enemy.Id, DamageNumberKind.EnemyDamage, $"{beforeClick - afterClick}", "colpito il nemico di prova", fades: true));

        // Voltato dall'altra parte non lo colpisce.
        await Look(host, testPlay, Mathf.Pi);
        SkipCooldowns(main.Simulation);
        testPlay.PlayerCombat.Attack();
        if (enemy.Health.Current != afterClick)
        {
            failures.Add("combattimento: l'attacco colpisce il nemico alle spalle del personaggio");
        }

        // Con un'arma indossata il colpo è quello con l'arma.
        var rules = new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid);
        var weapon = content.Items.All.First(item => item.Kind == ItemKind.Weapon && item.ClassTags.Intersect(characterClass.Tags).Any());
        rules.Add(carried.Inventory, weapon.Id, 1);
        var equipped = rules.Equip(carried.Inventory, 0, carried.Equipment, characterClass);
        await Frames(host);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        await Frames(host);
        SkipCooldowns(main.Simulation);
        testPlay.PlayerCombat.Attack();
        if (!equipped.IsSuccess || animator?.Motion?.Hit?.StartsWith(CharacterMotion.Attack, StringComparison.Ordinal) != true || (!characterClass.ShowsWeapon && animator.Motion.Hit != CharacterMotion.Attack))
        {
            failures.Add($"combattimento: con {weapon.Id} indossata (riuscito {equipped.IsSuccess}) si vede «{animator?.Motion?.Hit}», non il colpo con l'arma");
        }

        rules.Unequip(carried.Equipment, EquipmentSlot.Weapon, carried.Inventory);
        rules.Remove(carried.Inventory, 0, 1);

        await Look(host, testPlay, 0f);

        // Il colpo subito: il nemico colpisce (comando di prova), il personaggio lampeggia e l'HUD scende.
        DamageNumbersCheck.Clear(testPlay);
        for (var hit = 0; hit < 3; hit++)
        {
            testPlay.DummyHitsPlayer();
        }

        await Frames(host);
        var hurt = player.Health.Current;
        if (hurt >= max || !testPlay.PlayerHitFlash.IsFlashing || hud.HealthLabel.Text != $"{hurt}/{max}")
        {
            failures.Add($"combattimento: colpito, il personaggio ha vita {hurt}/{max}, lampo {testPlay.PlayerHitFlash.IsFlashing}, HUD «{hud.HealthLabel.Text}»");
        }

        // SNZ-225: i tre colpi ravvicinati compaiono sopra il personaggio col colore degli alleati, ognuno nella sua corsia.
        failures.AddRange(await DamageNumbersCheck.Several(host, testPlay, player.Id, DamageNumberKind.AllyDamage, 3, max - hurt, "colpito tre volte il personaggio"));

        // Senza pozioni il tasto rapido non fa niente.
        Push(host, new InputEventKey { PhysicalKeycode = Key.R, Keycode = Key.R, Pressed = true });
        if (player.Health.Current != hurt)
        {
            failures.Add("combattimento: senza pozioni il tasto rapido cambia la vita");
        }

        failures.AddRange(await PotionsHealAndAreConsumed(host, main, testPlay, carried, potion, hurt));

        // Il nemico a vita zero: EnemyKilled dà l'esperienza, poi l'animazione e la sparizione.
        var progression = main.Simulation.State.Progression;
        var experience = progression.ProgressOf(characterId).Experience;
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        for (var swing = 0; swing < 100 && !enemy.Health.IsDead; swing++)
        {
            SkipCooldowns(main.Simulation);
            testPlay.PlayerCombat.Attack();
        }

        var gained = progression.ProgressOf(characterId).Experience - experience;
        if (!enemy.Health.IsDead || gained != content.Parameters.Progression.ExperiencePerKill)
        {
            failures.Add($"combattimento: il nemico di prova morto {enemy.Health.IsDead} dà {gained} di esperienza, non {content.Parameters.Progression.ExperiencePerKill}");
        }

        // L'esperienza dell'uccisione è già nel salvataggio, senza aspettare un altro salvataggio.
        var afterKill = new CampaignStore(SaveLocation.OpenStorage(), content).Load(main.Campaign!.CampaignId);
        var savedExperience = afterKill.IsSuccess ? afterKill.Value.Characters[0].Experience : -1;
        if (savedExperience != progression.ProgressOf(characterId).Experience)
        {
            failures.Add($"combattimento: dopo l'uccisione il salvataggio ha esperienza {savedExperience}, non {progression.ProgressOf(characterId).Experience}");
        }

        // Comincia a morire quando il colpo si vede arrivare.
        for (var frame = 0; frame < 30 && !dummy.IsDying; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        if (!dummy.IsDying || testPlay.Dummy is null)
        {
            failures.Add("combattimento: il nemico a vita zero non comincia l'animazione della morte (o sparisce subito)");
        }

        await host.ToSignal(host.GetTree().CreateTimer(dummy.DeathSeconds + 0.3), SceneTreeTimer.SignalName.Timeout);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        if (testPlay.Dummy is not null || main.Simulation.State.Combat.TryGet(enemy.Id, out _))
        {
            failures.Add("combattimento: dopo l'animazione il nemico morto non è sparito");
        }

        Localization.SetLanguage("en", persist: false);
        hud.Refresh();
        if (hud.HealthLabel.Text.Any(char.IsLetter) || !hud.HealthLabel.Text.Contains('/'))
        {
            failures.Add($"combattimento: in inglese l'HUD mostra, invece di soli numeri x/y, «{hud.HealthLabel.Text}»");
        }

        // A vita zero il personaggio cade: lo dice il combattente, non l'animazione.
        Damage.Deal(enemy, player, player.Health.Current, main.Simulation.Events.Publish);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        if (!player.Health.IsDead || animator?.IsDead != true)
        {
            failures.Add("combattimento: a vita zero il personaggio non mostra la morte");
        }
    }

    // SNZ-220: la pozione si beve dal rombo delle scorciatoie. Finché non lo si sistema il posto in alto è della pozione (tasto 1, croce
    // in su); lasciata dall'inventario sul posto a sinistra si beve col 4 e il rombo resta nelle impostazioni di questo PC.
    private static async Task<List<string>> PotionsHealAndAreConsumed(Node host, Main main, TestPlay testPlay, Sanzen.Gameplay.CarriedItems carried, ItemDef potion, int hurt)
    {
        var failures = new List<string>();
        var content = main.Simulation!.Content;
        var player = testPlay.PlayerCombat.Combatant!;
        var hud = testPlay.Hud;
        var up = (int)QuickSlot.Up;
        new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid).Add(carried.Inventory, potion.Id, 3);
        await Frames(host);
        if (hud.QuickSlots[up].Disabled || hud.QuickSlots[up].Icon is null || hud.QuickCounts[up].Text != "3")
        {
            failures.Add($"combattimento: con tre pozioni il posto in alto del rombo mostra «{hud.QuickCounts[up].Text}» (spento {hud.QuickSlots[up].Disabled}, icona {hud.QuickSlots[up].Icon is not null})");
        }

        // Con l'inventario aperto non si beve: né col tasto 1, né con la croce in su.
        await ToggleInventory(host, main, open: true, failures);
        Push(host, new InputEventKey { PhysicalKeycode = Key.Key1, Keycode = Key.Key1, Pressed = true });
        Push(host, new InputEventJoypadButton { ButtonIndex = JoyButton.DpadUp, Pressed = true });
        await Frames(host);
        if (player.Health.Current != hurt || testPlay.PlayerCombat.PotionCount != 3 || !hud.QuickSlots[up].Disabled)
        {
            failures.Add($"combattimento: a inventario aperto si beve (vita {hurt} → {player.Health.Current}, {testPlay.PlayerCombat.PotionCount} pozioni) o il rombo è acceso (spento {hud.QuickSlots[up].Disabled})");
        }

        await ToggleInventory(host, main, open: false, failures);
        DamageNumbersCheck.Clear(testPlay);
        var pace = testPlay.PlayerCombat.PaceShare;
        Push(host, new InputEventKey { PhysicalKeycode = Key.Key1, Keycode = Key.Key1, Pressed = true });
        await Frames(host);
        var expected = Math.Min(player.Health.Max, hurt + potion.Heal);

        // SNZ-383: la pozione si beve in un tempo, con la fialetta alla bocca, e subito dopo l'uso la vita non cambia.
        var timing = content.Parameters.Combat;
        var drinking = testPlay.Player.Animator.Motion?.ForgeGesture;
        if (player.Health.Current != hurt || testPlay.PlayerCombat.PotionCount != 2 || !testPlay.PlayerCombat.IsDrinking || drinking != CharacterMotion.PotionDrink
            || testPlay.PlayerCombat.PaceShare >= pace)
        {
            failures.Add($"combattimento: subito dopo la pozione la vita è {player.Health.Current} (attesa {hurt}: la cura arriva dopo), {testPlay.PlayerCombat.PotionCount} pozioni (attese 2), bevendo {testPlay.PlayerCombat.IsDrinking}, la clip «{drinking}» (attesa {CharacterMotion.PotionDrink}), l'andatura {testPlay.PlayerCombat.PaceShare} (attesa meno di {pace})");
        }

        // SNZ-225: la cura compare sopra il personaggio, coi punti resi: finito di bere, a pezzi (SNZ-383), e la vita sale un po' per volta. Il tempo
        // passa solo per il bere e per la cura: col resto del combattimento le prove di prima (il nemico di prova a 5 punti, i colpi in corso)
        // andrebbero avanti da sole.
        Drink(player, timing.DrinkSeconds);
        if (player.Health.Current != hurt || testPlay.PlayerCombat.IsDrinking)
        {
            failures.Add($"combattimento: finito di bere la vita è {player.Health.Current} (attesa ancora {hurt}), bevendo ancora {testPlay.PlayerCombat.IsDrinking}");
        }

        Drink(player, timing.PotionHealTickSeconds);
        var ticks = PotionMending.TicksOf(timing.PotionHealSeconds, timing.PotionHealTickSeconds);
        var first = Math.Min(PotionMending.Share(potion.Heal, ticks, 1), expected - hurt);
        failures.AddRange(await DamageNumbersCheck.One(host, testPlay, player.Id, DamageNumberKind.Heal, $"+{first}", "bevuta la pozione, il primo pezzo della cura"));
        var partway = player.Health.Current;
        if (partway != hurt + first || (expected - hurt > first && partway >= expected))
        {
            failures.Add($"combattimento: col primo pezzo della cura la vita va da {hurt} a {partway} (attesa {hurt + first}, sotto {expected})");
        }

        Drink(player, timing.PotionHealSeconds);
        await Frames(host);
        if (player.Health.Current != expected || testPlay.PlayerCombat.PotionCount != 2 || hud.QuickCounts[up].Text != "2")
        {
            failures.Add($"combattimento: col tasto 1 la vita va a {player.Health.Current} (attesa {expected}) e restano {testPlay.PlayerCombat.PotionCount} pozioni (il rombo dice «{hud.QuickCounts[up].Text}»), non 2");
        }

        var saved = new CampaignStore(SaveLocation.OpenStorage(), content).Load(main.Campaign!.CampaignId);
        var savedPotions = saved.IsSuccess ? saved.Value.Characters[0].Inventory.Where(stack => stack.Item.ItemId == potion.Id).Sum(stack => stack.Item.Quantity) : -1;
        if (savedPotions != 2)
        {
            failures.Add($"combattimento: dopo la pozione il salvataggio ne ha {savedPotions}, non 2");
        }

        // A vita piena la pozione non si beve: niente cambia e il posto è spento.
        if (player.Health.Current == player.Health.Max)
        {
            Push(host, new InputEventJoypadButton { ButtonIndex = JoyButton.DpadUp, Pressed = true });
            await Frames(host);
            if (testPlay.PlayerCombat.PotionCount != 2 || !hud.QuickSlots[up].Disabled || hud.QuickCounts[up].Text != "2")
            {
                failures.Add($"combattimento: a vita piena restano {testPlay.PlayerCombat.PotionCount} pozioni (attese 2) e il rombo dice «{hud.QuickCounts[up].Text}», spento {hud.QuickSlots[up].Disabled}");
            }
        }
        else
        {
            failures.Add($"combattimento: la prova si aspettava la vita piena dopo la pozione ({player.Health.Current}/{player.Health.Max})");
        }

        testPlay.DummyHitsPlayer();
        Push(host, new InputEventJoypadButton { ButtonIndex = JoyButton.DpadUp, Pressed = true });
        await Frames(host);
        if (testPlay.PlayerCombat.PotionCount != 1)
        {
            failures.Add($"combattimento: ferito, con la croce in su la seconda pozione non si beve ({testPlay.PlayerCombat.PotionCount} rimaste)");
        }

        Drink(player, timing.DrinkSeconds + timing.PotionHealSeconds); // mentre si beve non se ne beve un'altra (SNZ-383)

        failures.AddRange(await TheQuickBarIsArrangedFromTheInventory(host, main, testPlay, carried, potion));
        return failures;
    }

    // La pozione presa nella griglia e lasciata sul posto a sinistra del rombo: il posto in alto si svuota, il tasto 4 la beve, e il
    // rombo sistemato si rilegge dalle impostazioni.
    private static async Task<List<string>> TheQuickBarIsArrangedFromTheInventory(Node host, Main main, TestPlay testPlay, Sanzen.Gameplay.CarriedItems carried, ItemDef potion)
    {
        var failures = new List<string>();
        var hud = testPlay.Hud;
        var left = (int)QuickSlot.Left;
        await ToggleInventory(host, main, open: true, failures);
        var screen = main.Inventory!;
        var slot = carried.Inventory.Slots.ToList().FindIndex(pile => pile?.ItemId == potion.Id);
        screen.Grid.Choose(slot);
        screen.Figure.QuickSlots[left].EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(host);
        var bar = testPlay.PlayerCombat.Quick!.Bar;
        if (!bar.Arranged || bar[QuickSlot.Left] != potion.Id || bar[QuickSlot.Up] is not null || screen.Figure.QuickSlots[left].Icon is null)
        {
            failures.Add($"combattimento: lasciata la pozione sul posto a sinistra il rombo è {bar}");
        }

        if (!QuickBarSettings.Load(testPlay.Play!.CharacterId).Equals(bar))
        {
            failures.Add($"combattimento: il rombo sistemato non è nelle impostazioni ({QuickBarSettings.Load(testPlay.Play!.CharacterId)})");
        }

        await ToggleInventory(host, main, open: false, failures);
        testPlay.DummyHitsPlayer();
        Push(host, new InputEventKey { PhysicalKeycode = Key.Key1, Keycode = Key.Key1, Pressed = true });
        await Frames(host);
        if (testPlay.PlayerCombat.PotionCount != 1)
        {
            failures.Add("combattimento: col posto in alto vuoto il tasto 1 beve lo stesso");
        }

        Push(host, new InputEventKey { PhysicalKeycode = Key.Key4, Keycode = Key.Key4, Pressed = true });
        await Frames(host);
        if (testPlay.PlayerCombat.PotionCount != 0 || hud.QuickCounts[left].Text != "0" || !hud.QuickSlots[left].Disabled || hud.QuickSlots[left].Icon is null)
        {
            failures.Add($"combattimento: col tasto 4 restano {testPlay.PlayerCombat.PotionCount} pozioni (attese 0) e il posto a sinistra dice «{hud.QuickCounts[left].Text}», spento {hud.QuickSlots[left].Disabled}, con l'icona {hud.QuickSlots[left].Icon is not null}");
        }

        return failures;
    }

    /// <summary>
    /// Coi comandi di prova spenti (il gioco esportato senza <c>--debug-commands</c>) la scena di prova non ha il
    /// nemico di prova: niente esperienza senza limite nel salvataggio vero.
    /// </summary>
    public static async Task<List<string>> NoDummyWithoutDebugCommands(Node host, PackedScene testPlayScene)
    {
        var failures = new List<string>();
        var testPlay = testPlayScene.Instantiate<TestPlay>();
        testPlay.DebugCommandsOverride = false;
        host.AddChild(testPlay);
        await Frames(host);
        Push(host, new InputEventKey { PhysicalKeycode = TestPlay.PerformanceKey, Pressed = true });
        if (testPlay.DebugCommandsEnabled || testPlay.Dummy is not null || testPlay.Performance is not null
            || testPlay.GetNodeOrNull<SlowFrameLog>(SlowFrameLog.NodeName) is not null)
        {
            failures.Add($"combattimento: coi comandi di prova spenti la scena di prova ha il nemico di prova, la riga di misura o il registro dei fotogrammi lenti (comandi {testPlay.DebugCommandsEnabled})");
        }

        host.RemoveChild(testPlay);
        testPlay.Free();
        return failures;
    }

    /// <summary>
    /// Il grilletto e l'inventario aperto (focus sull'interfaccia): col focus non si colpisce, ma lo stato del
    /// grilletto segue lo stesso. Rilasciato a inventario aperto, la prima pressione dopo la chiusura colpisce;
    /// premuto a inventario aperto e tenuto mentre si chiude, non colpisce finché non si rilascia e ripreme.
    /// </summary>
    private static async Task<List<string>> TriggerAcrossTheInventory(Node host, Main main, Sanzen.Core.Rules.Combat.Combatant enemy)
    {
        var failures = new List<string>();
        var simulation = main.Simulation!;
        var trigger = (float value) => Push(host, new InputEventJoypadMotion { Axis = JoyAxis.TriggerRight, AxisValue = value });

        SkipCooldowns(simulation);
        trigger(1f);
        var before = enemy.Health.Current;
        await ToggleInventory(host, main, open: true, failures);
        trigger(0f);
        await ToggleInventory(host, main, open: false, failures);
        SkipCooldowns(simulation);
        trigger(1f);
        if (enemy.Health.Current >= before)
        {
            failures.Add($"combattimento: grilletto rilasciato a inventario aperto, la prima pressione dopo la chiusura non colpisce ({before} → {enemy.Health.Current})");
        }

        trigger(0f);
        await ToggleInventory(host, main, open: true, failures);
        SkipCooldowns(simulation);
        before = enemy.Health.Current;
        trigger(1f);
        var whileOpen = enemy.Health.Current;
        await ToggleInventory(host, main, open: false, failures);
        trigger(1f);
        var heldAfterClosing = enemy.Health.Current;
        trigger(0f);
        trigger(1f);
        if (whileOpen != before || heldAfterClosing != before || enemy.Health.Current >= before)
        {
            failures.Add($"combattimento: grilletto premuto a inventario aperto {before} → {whileOpen}, tenuto dopo la chiusura → {heldAfterClosing}, rilasciato e ripremuto → {enemy.Health.Current}: attesi nessun colpo, nessun colpo, un colpo");
        }

        trigger(0f);
        return failures;
    }

    private static async Task ToggleInventory(Node host, Main main, bool open, List<string> failures)
    {
        // Col Back del controller, come chi ci gioca.
        Push(host, new InputEventJoypadButton { ButtonIndex = JoyButton.Back, Pressed = true });
        Push(host, new InputEventJoypadButton { ButtonIndex = JoyButton.Back, Pressed = false });
        await Frames(host);
        var focused = host.GetViewport().GuiGetFocusOwner() is { } focus && focus.IsVisibleInTree();
        if (main.Inventory?.Visible != open || focused != open)
        {
            failures.Add($"combattimento: l'inventario non si {(open ? "apre col focus" : "chiude")} con Back (visibile {main.Inventory?.Visible}, focus {focused})");
        }
    }

    /// <summary>Se l'attacco base della classe è di mischia.</summary>
    public static bool IsMelee(ContentDb content, ClassDef definition) =>
        definition.BasicAttack is { } attack && content.Abilities.Get(attack).Targeting.Shape == TargetShape.MeleeArc;

    /// <summary>Gira la vista verso <paramref name="yaw"/> e aspetta che la camera ci arrivi.</summary>
    private static async Task Look(Node host, TestPlay testPlay, float yaw)
    {
        testPlay.GetNode<ThirdPersonCamera>("ThirdPersonCamera").SetLook(yaw, 0f);
        await Frames(host);
    }

    /// <summary>Le ricariche finiscono subito: la prova non aspetta il tempo vero.</summary>
    private static void SkipCooldowns(Simulation simulation) => simulation.Tick(new SimTick(0, 60));

    // Il segnale process_frame arriva prima dei _Process dei nodi: due fotogrammi perché l'HUD si aggiorni.
    private static async Task Frames(Node host)
    {
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private static void Push(Node host, InputEvent inputEvent) => host.GetViewport().PushInput(inputEvent);

    // SNZ-383: passano tanti secondi per il bere e per la cura della pozione, e per nient'altro.
    private static void Drink(Combatant player, double seconds)
    {
        player.Statuses.Tick(seconds);
        player.Mending.Tick(seconds, player);
    }

    private static async Task<Main> Start(Node host, PackedScene mainScene)
    {
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        return main;
    }

    private static void Stop(Node host, Main main)
    {
        host.RemoveChild(main);
        main.Free();
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
