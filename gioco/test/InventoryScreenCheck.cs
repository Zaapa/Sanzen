using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Trees;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Models;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.Stats;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.UI;
using Sanzen.World;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di T-016, dalla scena principale coi dati veri e la cartella di prova, con eventi veri di
/// tastiera e controller (<see cref="Input.ParseInputEvent"/>): la schermata si apre e si chiude col tasto I e
/// col Back del controller (e si chiude con Esc e con B); aperta, l'albero non è in pausa, la simulazione va
/// avanti (un nemico ucciso intanto alza esperienza e livello a schermo) e il personaggio non risponde al
/// movimento, né dalla tastiera né dalla levetta; chiusa, risponde di nuovo. Vita massima, danno e difesa a
/// schermo sono quelli delle statistiche del combattente (T-018), anche indossata e tolta l'arma. Poi i dettagli di ogni oggetto
/// (nome, descrizione, valori di oggetti.json), indossare col controller, togliere e lasciare a terra con la
/// tastiera, raccogliere col controller (il focus torna al primo posto quando a terra non resta niente),
/// «Dai» disattivato senza compagni e attivo con un compagno finto entro <c>inventory.giveDistance</c>, il
/// cambio di lingua con la schermata aperta senza perdere il focus, e «Riempi (prova)» solo in debug. Dalla SNZ-43, i corpi a portata
/// di uno scambio finto: il nome del morto, una voce per pila e «Prendi tutto», che chiedono la pila o tutto; un corpo cambiato (un
/// numero nuovo) rifà la lista, uno lontano la toglie, e la risposta «già preso» si legge.
/// </summary>
public static class InventoryScreenCheck
{
    private const string CampaignName = "Prova T-016";
    private const int SettleFrames = 12;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var probe = await Start(host, mainScene);
        var content = probe.Simulation!.Content;
        var memberId = probe.Session.MemberId;
        Stop(host, probe);

        var characterClass = content.Classes.All.FirstOrDefault(definition => definition.Tags.Count > 0);
        var weapon = content.Items.All.FirstOrDefault(item => item.Kind == ItemKind.Weapon && item.Damage > 0 && item.ClassTags.Any(characterClass!.Tags.Contains));
        var armor = content.Items.All.FirstOrDefault(item => item.Kind == ItemKind.Armor && item.DamageReduction > 0 && item.ClassTags.Count == 0);
        var potion = content.Items.All.FirstOrDefault(item => item.Kind == ItemKind.Potion && item.Heal > 0);
        if (characterClass is null || weapon is null || armor is null || potion is null)
        {
            failures.Add("schermata dell'inventario: i dati non hanno una classe coi tags, un'arma adatta col danno, un'armatura con la difesa e una pozione con la cura");
            return failures;
        }

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaignId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(campaignId, CampaignName, "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(memberId, "Prova"), "Prova", content.Races.All[0].Id, characterClass.Id, content.Jobs.All[0].Id, new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);

        var main = await Start(host, mainScene);
        Localization.SetLanguage("it", persist: false);
        main.ContinueCampaign(campaignId);
        await Frames(host, 1);
        if (main.Inventory is not { Carried: { } carried } screen || main.World.GetChild(0) is not TestPlay play)
        {
            failures.Add("schermata dell'inventario: con «Continua» la scena di prova non ha l'inventario del personaggio");
            Stop(host, main);
            return failures;
        }

        failures.AddRange(await OpensAndClosesWithRealEvents(host, screen));
        failures.AddRange(await TheGameGoesOnAndThePlayerWalks(host, screen, play, content));
        if (!screen.Visible)
        {
            await Send(host, KeyPress(Godot.Key.I));
        }

        if (screen.FillButton.Visible != OS.IsDebugBuild())
        {
            failures.Add($"schermata dell'inventario: «Riempi (prova)» è {(screen.FillButton.Visible ? "visibile" : "nascosto")} in una build {(OS.IsDebugBuild() ? "di debug" : "esportata")}");
        }

        screen.FillButton.EmitSignal(BaseButton.SignalName.Pressed);
        failures.AddRange(await DetailsShowNameDescriptionAndValues(host, screen, carried, [weapon, armor, potion]));
        failures.AddRange(await WearTakeOffDropAndPickUp(host, screen, carried, weapon, play.PlayerCombat.Combatant!.Stats));
        failures.AddRange(await GiveOnlyToANearbyCompanion(host, screen, carried, content));
        failures.AddRange(await TakeFromANearbyCorpse(host, screen, potion, weapon));
        failures.AddRange(await OnlyTheOpenedCorpse(host, screen, potion, weapon));
        failures.AddRange(await AnOpenedChest(host, screen, carried, potion, weapon, content));
        failures.AddRange(await LootCommandsCheck.Run(host, screen, carried, potion, weapon, content));
        failures.AddRange(await LanguageChangeKeepsTheFocus(host, screen, carried));
        failures.AddRange(await InventoryGridCheck.Run(host, screen, carried, content, armor));
        failures.AddRange(await InventoryCommandsCheck.Run(host, screen, carried, screen.Exchange!, armor));
        failures.AddRange(await ItemGradeCheck.Run(host, screen, carried, content, weapon, play.PlayerCombat.Combatant!.Stats));
        failures.AddRange(await PotionGradeCheck.Run(host, screen, carried, content, play.PlayerCombat));

        await Send(host, KeyPress(Godot.Key.Escape, physical: false));
        if (screen.Visible)
        {
            failures.Add("schermata dell'inventario: Esc non la chiude");
        }

        Stop(host, main);
        return failures;
    }

    private static async Task<List<string>> OpensAndClosesWithRealEvents(Node host, InventoryScreen screen)
    {
        var failures = new List<string>();
        var steps = new (string Name, InputEvent Event, bool Open)[]
        {
            ("tasto I", KeyPress(Godot.Key.I), true),
            ("tasto I", KeyPress(Godot.Key.I), false),
            ("Back del controller", Button(JoyButton.Back), true),
            ("Back del controller", Button(JoyButton.Back), false),
            ("Back del controller", Button(JoyButton.Back), true),
            ("B del controller", Button(JoyButton.B), false),
        };
        foreach (var (name, inputEvent, open) in steps)
        {
            await Send(host, inputEvent);
            if (screen.Visible != open)
            {
                failures.Add($"schermata dell'inventario: con {name} è {(screen.Visible ? "aperta" : "chiusa")}, attesa {(open ? "aperta" : "chiusa")}");
            }
            else if (open && Focus(screen) != screen.SlotButtons.FirstOrDefault())
            {
                failures.Add($"schermata dell'inventario: aperta con {name}, il focus è su «{Focus(screen)?.Name}», atteso il primo posto");
            }
            else if (!open && Focus(screen) is { } owner && screen.IsAncestorOf(owner))
            {
                failures.Add($"schermata dell'inventario: chiusa con {name}, il focus resta su «{owner.Name}»");
            }
        }

        return failures;
    }

    private static async Task<List<string>> TheGameGoesOnAndThePlayerWalks(Node host, InventoryScreen screen, TestPlay play, ContentDb content)
    {
        var failures = new List<string>();
        var player = play.Player;
        TestFloor.Add(play, new Vector3(60f, 0f, 60f));
        TestFloor.Add(play, new Vector3(110f, 0f, 60f));
        player.GlobalPosition = new Vector3(60f, 0f, 60f);
        await Send(host, KeyPress(Godot.Key.I));
        var tree = host.GetTree();
        var physicsBefore = Engine.GetPhysicsFrames();
        await PhysicsFrames(host, 3);
        if (tree.Paused || Engine.GetPhysicsFrames() <= physicsBefore || !player.CanProcess())
        {
            failures.Add("schermata dell'inventario: aperta, il gioco si ferma (albero in pausa o fisica ferma)");
        }

        // La simulazione va avanti: un nodo dell'albero che dà vita, sbloccato intanto, alza la vita a schermo (SNZ-348: niente livelli né
        // esperienza; i nemici uccisi col comando di prova non cambiano niente).
        var stats = play.PlayerCombat.Combatant!.Stats;
        var progression = play.Play!.Simulation.State.Progression;
        var characterClass = screen.Carried!.CharacterClass;
        var healthBefore = stats.Rounded(StatId.MaxHealth);
        play.SimulateKillNearby();
        if (characterClass.Tree.FirstOrDefault(node => node.Effect is ModifierNodeEffectDef { Stat: StatId.MaxHealth, Kind: ModifierKind.Add } && node.Requires.Count == 0) is not { } tough)
        {
            failures.Add($"schermata dell'inventario: l'albero della classe {characterClass.Id} non ha un nodo senza prerequisiti che dà vita");
            return failures;
        }

        progression.AddClassPoints(play.Play.CharacterId, characterClass.Id, tough.Cost);
        var unlocked = progression.UnlockNode(play.Play.CharacterId, characterClass, tough.Id);
        await StatsSettle(host);
        var progress = progression.ProgressOf(play.Play.CharacterId);
        if (!unlocked.IsSuccess || stats.Rounded(StatId.MaxHealth) <= healthBefore
            || !screen.MaxHealthLabel.Text.Contains(Number(stats.Rounded(StatId.MaxHealth)), StringComparison.Ordinal)
            || !screen.JobExperienceLabel.Text.Contains(Number(progress.JobExperience), StringComparison.Ordinal))
        {
            failures.Add($"schermata dell'inventario: aperta, col nodo {tough.Id} sbloccato le statistiche non seguono la partita (vita {healthBefore} → {stats.Rounded(StatId.MaxHealth)}): {screen.MaxHealthLabel.Text} · {screen.JobExperienceLabel.Text}");
        }

        failures.AddRange(ShownStatsAreTheCombatants(screen, stats, $"col nodo {tough.Id}"));

        // SNZ-81: con l'inventario aperto il personaggio cammina, dalla tastiera e dalla levetta, e salta con Spazio; il focus resta
        // sulla stessa cella (la levetta non muove il cursore, Spazio non preme la cella), il puntatore resta libero.
        var focusBefore = Focus(screen);
        var start = player.GlobalPosition;
        Input.ParseInputEvent(KeyPress(Godot.Key.D));
        await PhysicsFrames(host, SettleFrames);
        Input.ParseInputEvent(KeyPress(Godot.Key.D, pressed: false));
        await PhysicsFrames(host, 2);
        if (Flat(player.GlobalPosition - start).Length() < 0.1f)
        {
            failures.Add("schermata dell'inventario: aperta, il personaggio non cammina con la tastiera");
        }

        start = player.GlobalPosition;
        Input.ParseInputEvent(new InputEventJoypadMotion { Device = 0, Axis = JoyAxis.LeftX, AxisValue = 1f });
        await PhysicsFrames(host, SettleFrames);
        Input.ParseInputEvent(new InputEventJoypadMotion { Device = 0, Axis = JoyAxis.LeftX, AxisValue = 0f });
        await PhysicsFrames(host, 2);
        if (Flat(player.GlobalPosition - start).Length() < 0.1f)
        {
            failures.Add("schermata dell'inventario: aperta, il personaggio non cammina con la levetta");
        }

        var height = player.GlobalPosition.Y;
        var highest = height;
        Input.ParseInputEvent(KeyPress(Godot.Key.Space));
        Input.ParseInputEvent(KeyPress(Godot.Key.Space, pressed: false));
        for (var frame = 0; frame < SettleFrames; frame++)
        {
            await PhysicsFrames(host, 1);
            highest = Math.Max(highest, player.GlobalPosition.Y);
        }

        if (highest - height < 0.1f)
        {
            failures.Add("schermata dell'inventario: aperta, Spazio non fa saltare");
        }

        if (Focus(screen) is not { } owner || owner != focusBefore || host.GetTree().Root.FindChild("PointerControl", true, false) is PointerControl { Captured: true })
        {
            failures.Add($"schermata dell'inventario: camminando il focus passa da «{focusBefore?.Name}» a «{Focus(screen)?.Name}», o il puntatore è preso");
        }

        // Di nuovo al centro del pavimento: camminando ancora a schermata chiusa non se ne esce, e non si cade.
        player.GlobalPosition = new Vector3(60f, 0f, 60f);
        player.Velocity = Vector3.Zero;
        await PhysicsFrames(host, SettleFrames);

        await Send(host, KeyPress(Godot.Key.I));
        start = player.GlobalPosition;
        Input.ParseInputEvent(KeyPress(Godot.Key.D));
        await PhysicsFrames(host, SettleFrames);
        Input.ParseInputEvent(KeyPress(Godot.Key.D, pressed: false));
        await PhysicsFrames(host, 2);
        if (Flat(player.GlobalPosition - start).Length() < 0.1f)
        {
            failures.Add("schermata dell'inventario: chiusa, il personaggio non risponde più al movimento");
        }

        return failures;
    }

    private static async Task<List<string>> DetailsShowNameDescriptionAndValues(Node host, InventoryScreen screen, CarriedItems carried, IReadOnlyList<ItemDef> items)
    {
        var failures = new List<string>();

        // Col controller: dal primo posto la croce a destra porta al secondo, e i dettagli lo seguono.
        screen.SlotButtons[0].GrabFocus();
        await Send(host, Button(JoyButton.DpadRight));
        var second = carried.Inventory.CoveredBy(1) is { } anchor ? carried.Inventory.Slots[anchor] : null;
        if (Focus(screen) != screen.SlotButtons[1] || screen.Details.Item?.Id != second?.ItemId)
        {
            failures.Add($"schermata dell'inventario: con la croce a destra il focus è su «{Focus(screen)?.Name}» e i dettagli su «{screen.Details.Item?.Id.Value}», attesi il secondo posto e il suo oggetto");
        }

        foreach (var language in new[] { "it", "en" })
        {
            Localization.SetLanguage(language, persist: false);
            foreach (var item in items)
            {
                var slot = carried.Inventory.Slots.ToList().FindIndex(pile => pile?.ItemId == item.Id);
                if (slot < 0)
                {
                    failures.Add($"schermata dell'inventario: «Riempi (prova)» non ha messo {item.Id.Value} nell'inventario");
                    continue;
                }

                screen.SlotButtons[slot].GrabFocus();
                var name = Translate(ContentTextKeys.NameKey(ContentTextKeys.ItemType, item.Id.Value));
                var description = Translate(ContentTextKeys.DescriptionKey(ContentTextKeys.ItemType, item.Id.Value));
                var values = new[]
                {
                    item.Damage > 0 ? Value("inventory.value.damage", item.Damage) : null,
                    item.DamageReduction > 0 ? Value("inventory.value.defense", item.DamageReduction) : null,
                    item.Heal > 0 ? Value("inventory.value.heal", item.Heal) : null,
                }.OfType<string>().ToList();
                var details = screen.Details;
                if (!details.NameLabel.Text.Contains(name, StringComparison.Ordinal) || details.DescriptionLabel.Text != description
                    || values.Count == 0 || values.Any(value => !details.ValuesLabel.Text.Contains(value, StringComparison.Ordinal))
                    || details.ValuesLabel.Text.Contains("inventory.", StringComparison.Ordinal))
                {
                    failures.Add($"schermata dell'inventario ({language}): i dettagli di {item.Id.Value} sono «{details.NameLabel.Text}» · «{details.DescriptionLabel.Text}» · «{details.ValuesLabel.Text.Replace('\n', '/')}», attesi «{name}», «{description}» e «{string.Join("/", values)}»");
                }
            }
        }

        Localization.SetLanguage("it", persist: false);
        return failures;
    }

    // SNZ-199, SNZ-81: ogni pila ha nella griglia un riquadro con l'icona del suo oggetto, alla misura dell'oggetto; un posto vuoto
    // nessun riquadro. L'arma indossata e la pila a terra mostrano la loro icona.
    private static int IconMargin(InventoryScreen screen) => screen.Grid.GetThemeConstant("icon_margin", "InventoryGrid");

    private static List<string> IconsFollowTheItems(InventoryScreen screen, CarriedItems carried, ItemDef weapon)
    {
        var failures = new List<string>();
        var cell = screen.SlotButtons[0].Size.X;
        for (var slot = 0; slot < screen.SlotButtons.Count; slot++)
        {
            var pile = carried.Inventory.Slots[slot];
            var expected = pile is null ? null : ItemIcon.Of(pile.ItemId);
            var tile = screen.Grid.Tiles.GetValueOrDefault(slot);
            if (tile?.Icon.Texture != expected || (pile is not null && expected is null))
            {
                failures.Add($"schermata dell'inventario: il posto {slot} ({pile?.ItemId.Value ?? "vuoto"}) mostra l'icona «{tile?.Icon.Texture?.ResourcePath}», attesa «{expected?.ResourcePath}»");
            }
            else if (pile is not null && tile is not null)
            {
                var size = carried.Inventory.SizeOf(pile.ItemId);
                var inset = 2f * screen.Grid.GetThemeConstant("tile_inset", "InventoryGrid");
                if (Mathf.RoundToInt((tile.Frame.Size.X + inset) / cell) != size.Width || Mathf.RoundToInt((tile.Frame.Size.Y + inset) / cell) != size.Height)
                {
                    failures.Add($"schermata dell'inventario: il riquadro di {pile.ItemId.Value} è {tile.Frame.Size}, l'oggetto è {size.Width}×{size.Height} celle da {cell} px");
                }

                // SNZ-81: l'icona sta dentro le sue celle col margine del tema, uguale sui quattro lati e per ogni misura.
                var cells = tile.Frame.GetGlobalRect().Grow(inset / 2f);
                var inside = cells.Grow(-IconMargin(screen));
                var icon = tile.Icon.GetGlobalRect();
                if (!inside.Grow(0.5f).Encloses(icon) || icon.Size.X < inside.Size.X - 1f || icon.Size.Y < inside.Size.Y - 1f)
                {
                    failures.Add($"schermata dell'inventario: l'icona di {pile.ItemId.Value} è {icon}, attesa {inside} dentro le celle {cells}");
                }
            }
        }

        var worn = ItemIcon.Of(weapon.Id);
        if (worn is null || screen.WeaponButton.Icon != worn || worn.GetWidth() != IconRenderer.PixelsPerCell)
        {
            failures.Add($"schermata dell'inventario: l'arma indossata mostra «{screen.WeaponButton.Icon?.ResourcePath}», attesa {ItemIcon.PathOf(weapon.Id)} larga {IconRenderer.PixelsPerCell} px");
        }

        if (screen.GroundButtons.FirstOrDefault() is not { Icon: not null } ground)
        {
            failures.Add("schermata dell'inventario: la pila a terra non mostra l'icona del suo oggetto");
        }
        else
        {
            // Anche a terra e negli slot dell'avatar l'icona tiene il margine: al più l'80% del lato di una cella.
            var margin = IconMargin(screen);
            var largest = cell - (2 * margin);
            var style = ground.GetThemeStylebox("normal");
            if (!ground.ExpandIcon || ground.GetThemeConstant("icon_max_width") > largest || style.GetMargin(Side.Top) < margin || style.GetMargin(Side.Bottom) < margin
                || ground.Size.Y - style.GetMargin(Side.Top) - style.GetMargin(Side.Bottom) > largest + 0.5f)
            {
                failures.Add($"schermata dell'inventario: l'icona della pila a terra non tiene il margine di {margin} px (larga al più {ground.GetThemeConstant("icon_max_width")}, alto {ground.Size.Y})");
            }
        }

        var slotStyle = screen.WeaponButton.GetThemeStylebox("normal");
        var slotMargin = Enum.GetValues<Side>().Min(side => slotStyle.GetMargin(side));
        if (!screen.WeaponButton.ExpandIcon || slotMargin < IconMargin(screen))
        {
            failures.Add($"schermata dell'inventario: negli slot dell'avatar l'icona sta a {slotMargin} px dal bordo, attesi {IconMargin(screen)}");
        }

        if (IconMargin(screen) * 10 < cell)
        {
            failures.Add($"schermata dell'inventario: il margine delle icone ({IconMargin(screen)} px) le lascia più grandi dell'80% della cella di {cell} px");
        }

        return failures;
    }

    private static async Task<List<string>> WearTakeOffDropAndPickUp(Node host, InventoryScreen screen, CarriedItems carried, ItemDef weapon, Stats stats)
    {
        var failures = new List<string>();
        var unarmed = stats.Rounded(StatId.Damage);

        // Indossa col controller: A sul posto dell'arma, poi A su «Indossa».
        var slot = carried.Inventory.Slots.ToList().FindIndex(pile => pile?.ItemId == weapon.Id);
        screen.SlotButtons[slot].GrabFocus();
        await Send(host, Button(JoyButton.A));
        screen.EquipButton.GrabFocus();
        await Send(host, Button(JoyButton.A));
        await StatsSettle(host);
        if (carried.Equipment.Weapon?.ItemId != weapon.Id || stats.Rounded(StatId.Damage) != unarmed + weapon.Damage)
        {
            failures.Add($"schermata dell'inventario: col controller l'arma non si indossa o il danno del combattente ({unarmed} → {stats.Rounded(StatId.Damage)}) non la conta: «{screen.Figure.WornText(EquipmentSlot.Weapon)}» · «{screen.MessageLabel.Text}»");
        }

        failures.AddRange(ShownStatsAreTheCombatants(screen, stats, "con l'arma indossata"));

        // Togli con la tastiera: Invio sull'arma. L'inventario è pieno (il comando di prova), quindi prima si libera un posto.
        var first = carried.Inventory.Slots.ToList().FindIndex(pile => pile is not null);
        screen.SlotButtons[first].GrabFocus();
        await Send(host, KeyPress(Godot.Key.Enter, physical: false));
        screen.DropButton.GrabFocus();
        await Send(host, KeyPress(Godot.Key.Enter, physical: false));
        if (carried.Inventory.Slots[first] is not null || screen.GroundButtons.Count != 1)
        {
            failures.Add($"schermata dell'inventario: con la tastiera «Lascia a terra» non porta la pila a terra ({screen.GroundButtons.Count} pile a terra, «{screen.MessageLabel.Text}»)");
        }

        failures.AddRange(IconsFollowTheItems(screen, carried, weapon));

        var match = screen.GetParent().GetNode<MatchSync>("Match");
        var player = screen.GetParent<TestPlay>().Player;
        var placed = match.Entities.Values.OfType<GroundItem>().ToList();
        if (placed.Count != 1 || placed[0].GlobalPosition.DistanceTo(player.GlobalPosition) > 0.01f || !placed[0].IsVisibleInTree()
            || placed[0].Label.Text != screen.GroundButtons.FirstOrDefault()?.Text)
        {
            failures.Add($"schermata dell'inventario: da soli la pila lasciata non ha il suo segnaposto dove sta il personaggio ({placed.Count}, «{placed.FirstOrDefault()?.Label.Text}»)");
        }

        // Da lontano la pila non si raccoglie e non è fra le voci; tornando vicino sì.
        var near = player.GlobalPosition;
        player.GlobalPosition = near + new Vector3(50f, 0f, 0f);
        await Frames(host, 2);
        var offeredFar = screen.GroundButtons.Count;
        match.RequestPickup(match.Entities.First(entity => entity.Value is GroundItem).Key);
        var answeredFar = screen.MessageLabel.Text;
        player.GlobalPosition = near;
        await Frames(host, 2);
        if (offeredFar != 0 || match.Entities.Values.OfType<GroundItem>().Count() != 1 || answeredFar != Translate("error." + InventoryErrorCodes.PickUpTooFar) || screen.GroundButtons.Count != 1)
        {
            failures.Add($"schermata dell'inventario: da lontano la pila si raccoglie o è fra le voci ({offeredFar}, «{answeredFar}»), o da vicino non torna ({screen.GroundButtons.Count})");
        }

        screen.WeaponButton.GrabFocus();
        await Send(host, KeyPress(Godot.Key.Enter, physical: false));
        if (carried.Equipment.Weapon is not null || !carried.Inventory.Slots.Any(pile => pile?.ItemId == weapon.Id) || screen.Details.Item is not null)
        {
            failures.Add($"schermata dell'inventario: con la tastiera l'arma non si toglie: «{screen.Figure.WornText(EquipmentSlot.Weapon)}» · «{screen.MessageLabel.Text}»");
        }

        await StatsSettle(host);
        if (stats.Rounded(StatId.Damage) != unarmed)
        {
            failures.Add($"schermata dell'inventario: tolta l'arma il danno del combattente è {stats.Rounded(StatId.Damage)}, atteso {unarmed}");
        }

        failures.AddRange(ShownStatsAreTheCombatants(screen, stats, "tolta l'arma"));

        // Raccogli col controller l'ultima pila a terra: a terra non resta niente, e il focus va sul primo posto.
        slot = carried.Inventory.Slots.ToList().FindIndex(pile => pile?.ItemId == weapon.Id);
        screen.SlotButtons[slot].GrabFocus();
        await Send(host, Button(JoyButton.A));
        screen.DropButton.GrabFocus();
        await Send(host, Button(JoyButton.A));
        while (screen.GroundButtons.Count > 1)
        {
            screen.GroundButtons[0].GrabFocus();
            await Send(host, Button(JoyButton.A));
        }

        screen.GroundButtons.FirstOrDefault()?.GrabFocus();
        await Send(host, Button(JoyButton.A));
        if (screen.GroundButtons.Count != 0 || Focus(screen) != screen.SlotButtons[0])
        {
            failures.Add($"schermata dell'inventario: raccolta l'ultima pila a terra ({screen.GroundButtons.Count} restano) il focus è su «{Focus(screen)?.Name}», atteso il primo posto");
        }

        await Send(host, Button(JoyButton.DpadDown));
        if (Focus(screen) is not { } owner || !screen.IsAncestorOf(owner))
        {
            failures.Add("schermata dell'inventario: dopo la raccolta la schermata non si naviga più col controller");
        }

        return failures;
    }

    private static async Task<List<string>> GiveOnlyToANearbyCompanion(Node host, InventoryScreen screen, CarriedItems carried, ContentDb content)
    {
        var failures = new List<string>();
        await Frames(host, 1);
        if (!screen.GiveButton.Visible || !screen.GiveButton.Disabled || screen.GiveTargetButtons.Count != 0)
        {
            failures.Add("schermata dell'inventario: senza compagni «Dai a un compagno vicino» non è disattivato");
        }

        var distance = (float)content.Parameters.Inventory.GiveDistance;
        var companions = new FakeCompanions { Giver = new CoreVector3(10f, 0f, 10f) };
        var friend = new Companion(Guid.NewGuid(), "Ettore", new CoreVector3(10f + (distance * 0.9f), 0f, 10f));
        companions.Companions.Add(friend with { Position = new CoreVector3(10f + (distance * 1.1f), 0f, 10f) });
        var exchange = new FakeExchange();
        var (realCompanions, realExchange) = (screen.Companions, screen.Exchange);
        screen.Companions = companions;
        screen.Exchange = exchange;
        await Frames(host, 1);
        if (screen.GiveTargetButtons.Count != 0 || !screen.GiveButton.Disabled)
        {
            failures.Add("schermata dell'inventario: un compagno oltre inventory.giveDistance accende «Dai»");
        }

        companions.Companions[0] = friend;
        await Frames(host, 1);
        if (screen.GiveTargetButtons.Count != 1 || screen.GiveButton.Visible || !screen.GiveTargetButtons[0].Text.Contains(friend.Name, StringComparison.Ordinal))
        {
            failures.Add($"schermata dell'inventario: un compagno entro inventory.giveDistance non accende «Dai a {friend.Name}» ({screen.GiveTargetButtons.Count} voci)");
            return failures;
        }

        // Col controller: A sul posto, poi A su «Dai a …»: la richiesta parte una volta, la pila resta finché
        // non c'è la risposta, e la risposta si legge a schermo.
        var slot = carried.Inventory.Slots.ToList().FindIndex(pile => pile is not null);
        var given = carried.Inventory.Slots[slot]!;
        screen.SlotButtons[slot].GrabFocus();
        await Send(host, Button(JoyButton.A));
        screen.GiveTargetButtons[0].GrabFocus();
        await Send(host, Button(JoyButton.A));
        if (exchange.Given.Count != 1 || exchange.Given[0] != (slot, friend.CharacterId) || carried.Inventory.Slots[slot] != given)
        {
            failures.Add($"schermata dell'inventario: «Dai a {friend.Name}» non chiede di dare la pila ({exchange.Given.Count} richieste) o la toglie prima della risposta");
        }

        exchange.Answer(InventoryErrorCodes.CompanionFull);
        if (screen.MessageLabel.Text != Translate("error." + InventoryErrorCodes.CompanionFull) || screen.MessageLabel.Text.StartsWith("error.", StringComparison.Ordinal))
        {
            failures.Add($"schermata dell'inventario: la risposta «il compagno è pieno» non si legge («{screen.MessageLabel.Text}»)");
        }

        // Mentre l'ospite decide l'inventario non si tocca.
        carried.Settling = true;
        screen.EquipButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (screen.MessageLabel.Text != Translate("error." + InventoryErrorCodes.Busy) || carried.Inventory.Slots[slot] != given)
        {
            failures.Add($"schermata dell'inventario: con una richiesta in corso l'inventario si tocca («{screen.MessageLabel.Text}»)");
        }

        carried.Settling = false;
        exchange.Answer(null);

        // Il compagno si allontana con la schermata aperta: la voce si spegne, e il focus resta sulla schermata.
        companions.Companions[0] = friend with { Position = new CoreVector3(10f + (distance * 2f), 0f, 10f) };
        await Frames(host, 2);
        if (screen.GiveTargetButtons.Count != 0 || !screen.GiveButton.Visible || !screen.GiveButton.Disabled
            || Focus(screen) is not { } owner || !screen.IsAncestorOf(owner))
        {
            failures.Add($"schermata dell'inventario: il compagno lontano lascia «Dai» acceso, o il focus esce dalla schermata («{Focus(screen)?.Name}»)");
        }

        screen.Companions = realCompanions;
        screen.Exchange = realExchange;
        return failures;
    }

    private static async Task<List<string>> TakeFromANearbyCorpse(Node host, InventoryScreen screen, ItemDef potion, ItemDef weapon)
    {
        var failures = new List<string>();
        var exchange = new FakeExchange();
        var realExchange = screen.Exchange;
        screen.Exchange = exchange;
        await Frames(host, 1);
        if (screen.Loot.Visible)
        {
            failures.Add("schermata dell'inventario: senza corpi vicini il pannello del corpo si vede");
        }

        // SNZ-240: E sul corpo apre il suo pannello al centro, con le pile in una griglia alla loro misura e «Prendi tutto».
        var key = Guid.NewGuid();
        var potions = new ItemPile(Guid.NewGuid(), potion.Id, 2);
        var blade = new ItemPile(Guid.NewGuid(), weapon.Id, 1);
        exchange.Corpses.Add(new CorpseInReach(41, "Ettore", [potions, blade], Key: key));
        screen.OpenCorpse(41);
        await Frames(host, 2);
        var loot = screen.Loot;
        var title = loot.Title.Text;
        var center = loot.GetGlobalRect().GetCenter();
        var middle = screen.GetViewportRect().Size / 2f;
        if (!loot.Visible || !title.Contains("Ettore", StringComparison.Ordinal) || title.StartsWith("inventory.", StringComparison.Ordinal) || loot.Grid.Tiles.Count != 2
            || loot.Shown?.SlotOf(1) is not { } bladeCell || Translate(loot.TakeAllButton.Text) == loot.TakeAllButton.Text
            || Math.Abs(center.X - middle.X) > 2f || Math.Abs(center.Y - middle.Y) > 2f || loot.GetGlobalRect().Intersects(screen.Panel.GetGlobalRect()))
        {
            failures.Add($"schermata dell'inventario: il corpo aperto non mostra nome, griglia e «Prendi tutto» al centro, accanto allo zaino («{title}», {loot.Grid.Tiles.Count} pile, «{loot.TakeAllButton.Text}», centro {center} su {middle}, {loot.GetGlobalRect()} e lo zaino {screen.Panel.GetGlobalRect()})");
            screen.Exchange = realExchange;
            return failures;
        }

        var size = loot.Grid.Tiles[bladeCell].Frame.Size;
        var cell = loot.Grid.GetThemeConstant("cell_size", "InventoryGrid");
        var inset = 2 * loot.Grid.GetThemeConstant("tile_inset", "InventoryGrid");
        var weaponSize = weapon.Size;
        if (Math.Abs(size.X - ((weaponSize.Width * cell) - inset)) > 1f || Math.Abs(size.Y - ((weaponSize.Height * cell) - inset)) > 1f)
        {
            failures.Add($"schermata dell'inventario: nel corpo l'arma {weaponSize.Width}×{weaponSize.Height} ha un riquadro di {size}");
        }

        // Col controller: A sulla seconda pila, poi su «Prendi tutto».
        loot.Grid.Cells[bladeCell].GrabFocus();
        await Send(host, Button(JoyButton.A));
        loot.TakeAllButton.GrabFocus();
        await Send(host, Button(JoyButton.A));
        if (!exchange.Taken.SequenceEqual([(41, (int?)1), (41, null)]) || screen.Details.Item?.Id != weapon.Id)
        {
            failures.Add($"schermata dell'inventario: la griglia del corpo non chiede la pila e tutto ({string.Join(", ", exchange.Taken)}), o i dettagli non seguono la pila col focus");
        }

        // Col mouse: la prima pila trascinata sullo zaino si chiede; lasciata sul corpo stesso torna dov'era.
        exchange.Taken.Clear();
        var firstCell = loot.Shown!.SlotOf(0)!.Value;
        var onPack = loot.Grid.DroppedOutside(firstCell, screen.Panel.GetGlobalRect().GetCenter());
        var onCorpse = loot.Grid.DroppedOutside(firstCell, loot.Title.GetGlobalRect().GetCenter());
        if (!onPack || onCorpse || !exchange.Taken.SequenceEqual([(41, (int?)0)]))
        {
            failures.Add($"schermata dell'inventario: la pila del corpo trascinata sullo zaino non si chiede, o altrove sì ({onPack}, {onCorpse}, {string.Join(", ", exchange.Taken)})");
        }

        exchange.Answer(Sanzen.Core.Rules.Death.CorpseErrorCodes.Changed);
        if (screen.MessageLabel.Text != Translate("error.corpse_changed") || screen.MessageLabel.Text.StartsWith("error.", StringComparison.Ordinal))
        {
            failures.Add($"schermata dell'inventario: la risposta «già preso» non si legge («{screen.MessageLabel.Text}»)");
        }

        // Il corpo cambia (un numero nuovo, lo stesso corpo): il pannello lo segue, col focus nella schermata; lontano, sparisce.
        loot.Grid.Cells[bladeCell].GrabFocus();
        exchange.Corpses[0] = new CorpseInReach(42, "Ettore", [potions], Key: key);
        await Frames(host, 1);
        if (!loot.Visible || loot.Grid.Tiles.Count != 1 || Focus(screen) is not { } owner || !screen.IsAncestorOf(owner))
        {
            failures.Add($"schermata dell'inventario: il corpo cambiato non rifà la griglia ({loot.Visible}, {loot.Grid.Tiles.Count} pile) o il focus esce dalla schermata");
        }

        exchange.Corpses.Clear();
        await Frames(host, 1);
        if (loot.Visible || Focus(screen) is not { } after || !screen.IsAncestorOf(after))
        {
            failures.Add("schermata dell'inventario: il corpo lontano resta a schermo, o il focus esce dalla schermata");
        }

        screen.Exchange = realExchange;
        return failures;
    }

    // SNZ-240: due corpi vicini; E su uno ne apre solo quello, e I non mostra nessun corpo.
    private static async Task<List<string>> OnlyTheOpenedCorpse(Node host, InventoryScreen screen, ItemDef potion, ItemDef weapon)
    {
        var failures = new List<string>();
        var exchange = new FakeExchange();
        var realExchange = screen.Exchange;
        var wasOpen = screen.Visible;
        if (wasOpen)
        {
            screen.Toggle();
        }

        screen.Exchange = exchange;
        exchange.Corpses.Add(new CorpseInReach(51, "Ettore", [new ItemPile(Guid.NewGuid(), potion.Id, 2)]));
        exchange.Corpses.Add(new CorpseInReach(52, "Achille", [new ItemPile(Guid.NewGuid(), weapon.Id, 1)]));
        screen.OpenCorpse(52);
        await Frames(host, 2);
        if (!screen.Visible || screen.CorpseTitles.Count != 1 || !screen.CorpseTitles[0].Contains("Achille", StringComparison.Ordinal))
        {
            failures.Add($"schermata dell'inventario: con due corpi vicini, E su uno ne mostra «{string.Join("», «", screen.CorpseTitles)}», atteso solo quello di Achille");
        }

        screen.Toggle();
        screen.Toggle();
        await Frames(host, 2);
        if (!screen.Visible || screen.CorpseTitles.Count != 0)
        {
            failures.Add($"schermata dell'inventario: aperta con I mostra i corpi «{string.Join("», «", screen.CorpseTitles)}»");
        }

        screen.Toggle();
        screen.Exchange = realExchange;
        if (wasOpen)
        {
            screen.Toggle();
        }

        return failures;
    }

    // SNZ-241: E sulla cassa apre la sua griglia accanto allo zaino, con le pile ai loro posti; si prende come da un corpo, e una pila dello
    // zaino trascinata sulla cassa, o con «Metti nella cassa», si mette dentro. Lontana, il pannello si chiude.
    private static async Task<List<string>> AnOpenedChest(Node host, InventoryScreen screen, CarriedItems carried, ItemDef potion, ItemDef weapon, ContentDb content)
    {
        const string Key = "campo_campione/Chest/19/1/19";
        var failures = new List<string>();
        var chests = new FakeChests();
        var realChests = screen.ChestExchange;
        screen.ChestExchange = chests;
        chests.InReach.Add(Key);
        screen.OpenChest(Key);
        await Frames(host, 2);
        if (!chests.Opened.SequenceEqual([Key]) || !screen.Visible || screen.Loot.Visible || screen.OpenedChest != Key)
        {
            failures.Add($"schermata dell'inventario: «Apri la cassa» non chiede la cassa all'ospite, o mostra qualcosa prima che risponda ({string.Join(", ", chests.Opened)}, {screen.Loot.Visible})");
        }

        var items = new CharacterInventory(6, 4, id => content.Items.Get(id).Size);
        items.Set(items.SlotAt(3, 1), new ItemPile(Guid.NewGuid(), weapon.Id, 1));
        items.Set(items.SlotAt(0, 0), new ItemPile(Guid.NewGuid(), potion.Id, 2));
        chests.Tell(Key, items);
        await Frames(host, 2);
        var loot = screen.Loot;
        var bladeCell = items.SlotAt(3, 1);
        if (!loot.Visible || loot.Title.Text != Translate("inventory.chest") || loot.Title.Text.StartsWith("inventory.", StringComparison.Ordinal)
            || loot.Grid.Tiles.Count != 2 || loot.Shown?.Grid.Slots[bladeCell]?.ItemId != weapon.Id || loot.GetGlobalRect().Intersects(screen.Panel.GetGlobalRect()))
        {
            failures.Add($"schermata dell'inventario: la cassa aperta non mostra titolo e pile ai loro posti accanto allo zaino («{loot.Title.Text}», {loot.Grid.Tiles.Count} pile)");
            screen.ChestExchange = realChests;
            return failures;
        }

        loot.Grid.Cells[bladeCell].GrabFocus();
        await Send(host, Button(JoyButton.A));
        loot.TakeAllButton.GrabFocus();
        await Send(host, Button(JoyButton.A));
        var onPack = loot.Grid.DroppedOutside(0, screen.Panel.GetGlobalRect().GetCenter());
        if (!chests.Taken.SequenceEqual([(Key, (int?)bladeCell), (Key, null), (Key, (int?)0)]) || !onPack)
        {
            failures.Add($"schermata dell'inventario: dalla cassa non si chiede la pila del suo posto, tutto, o la pila trascinata sullo zaino ({string.Join(", ", chests.Taken)})");
        }

        // Una pila dello zaino lasciata sulla cassa si mette dentro; con la pila presa c'è anche «Metti nella cassa».
        var slot = carried.Inventory.Slots.ToList().FindIndex(pile => pile is not null);
        var onChest = screen.Grid.DroppedOutside(slot, loot.Title.GetGlobalRect().GetCenter());
        screen.Grid.Cells[slot].GrabFocus();
        await Send(host, Button(JoyButton.A));
        await Frames(host, 1);
        var shown = screen.PutInChestButton.IsVisibleInTree();
        screen.PutInChestButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (!onChest || !shown || !chests.Put.SequenceEqual([(Key, slot), (Key, slot)]) || Translate(screen.PutInChestButton.Text) == screen.PutInChestButton.Text)
        {
            failures.Add($"schermata dell'inventario: una pila dello zaino non si mette nella cassa ({onChest}, «Metti nella cassa» {(shown ? "visibile" : "nascosto")}, {string.Join(", ", chests.Put)})");
        }

        screen.Grid.Release();
        chests.InReach.Clear();
        await Frames(host, 1);
        if (loot.Visible || screen.OpenedChest is not null || Focus(screen) is not { } after || !screen.IsAncestorOf(after))
        {
            failures.Add("schermata dell'inventario: la cassa lontana resta a schermo, o il focus esce dalla schermata");
        }

        screen.ChestExchange = realChests;
        return failures;
    }

    private static async Task<List<string>> LanguageChangeKeepsTheFocus(Node host, InventoryScreen screen, CarriedItems carried)
    {
        var failures = new List<string>();
        var slot = carried.Inventory.Slots.ToList().FindIndex(pile => pile is not null);
        screen.SlotButtons[slot].GrabFocus();
        await Send(host, Button(JoyButton.A));
        screen.DropButton.GrabFocus();
        await Send(host, Button(JoyButton.A));
        screen.GroundButtons.FirstOrDefault()?.GrabFocus();
        var groundItem = screen.Details.Item;

        Localization.SetLanguage("en", persist: false);
        await Frames(host, 1);
        if (screen.GroundButtons.Count != 1 || Focus(screen) != screen.GroundButtons[0] || screen.Details.Item != groundItem
            || !screen.MaxHealthLabel.Text.StartsWith(Translate("inventory.max_health").Split('{')[0], StringComparison.Ordinal))
        {
            failures.Add($"schermata dell'inventario: cambiando lingua con la schermata aperta il focus è su «{Focus(screen)?.Name}» (atteso il pulsante a terra) o i testi restano in italiano («{screen.MaxHealthLabel.Text}»)");
        }

        Localization.SetLanguage("it", persist: false);
        await Frames(host, 1);
        if (Focus(screen) is not { } owner || !screen.IsAncestorOf(owner))
        {
            failures.Add("schermata dell'inventario: tornando all'italiano il focus esce dalla schermata");
        }

        return failures;
    }

    /// <summary>Vita massima, danno e difesa a schermo sono quelli delle statistiche del combattente (T-018), un numero solo ciascuno.</summary>
    internal static IEnumerable<string> ShownStatsAreTheCombatants(InventoryScreen screen, Stats stats, string when)
    {
        var expected = new (Label Label, string Text)[]
        {
            (screen.MaxHealthLabel, $"Vita {Number(stats.Rounded(StatId.MaxHealth))}"),
            (screen.DamageLabel, $"Danno {Number(stats.Rounded(StatId.Damage))}"),
            (screen.DefenseLabel, $"Difesa {Number(stats.Rounded(StatId.DamageReduction))}"),
        };
        return expected
            .Where(pair => pair.Label.Text != pair.Text)
            .Select(pair => $"schermata dell'inventario: {when} mostra «{pair.Label.Text}», le statistiche del combattente dicono «{pair.Text}»");
    }

    /// <summary>
    /// Un passo di fisica, in cui la scena porta livello ed equipaggiamento nelle statistiche, e due fotogrammi: il
    /// segnale process_frame arriva prima dei _Process dello stesso giro.
    /// </summary>
    internal static async Task StatsSettle(Node host)
    {
        await PhysicsFrames(host, 1);
        await Frames(host, 2);
    }

    private static string Value(string key, int value) =>
        TextTemplate.Fill(Translate(key), new Dictionary<string, string> { ["value"] = Number(value) });

    private static string Translate(string key) => TranslationServer.Translate(key).ToString();

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static Control? Focus(Control screen) => screen.GetViewport().GuiGetFocusOwner();

    private static InputEventKey KeyPress(Key key, bool physical = true, bool pressed = true) => physical
        ? new InputEventKey { PhysicalKeycode = key, Pressed = pressed }
        : new InputEventKey { Keycode = key, Pressed = pressed };

    private static InputEventJoypadButton Button(JoyButton button) => new() { Device = 0, ButtonIndex = button, Pressed = true };

    /// <summary>Un evento vero, premuto e poi lasciato, come arriva dal dispositivo; poi un fotogramma.</summary>
    private static async Task Send(Node host, InputEvent pressed)
    {
        Input.ParseInputEvent(pressed);
        await Frames(host, 1);
        var released = (InputEvent)pressed.Duplicate();
        switch (released)
        {
            case InputEventKey key:
                key.Pressed = false;
                break;
            case InputEventJoypadButton button:
                button.Pressed = false;
                break;
        }

        Input.ParseInputEvent(released);
        await Frames(host, 1);
    }

    private static async Task Frames(Node host, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private static async Task PhysicsFrames(Node host, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private static Vector2 Flat(Vector3 vector) => new(vector.X, vector.Z);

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
}
