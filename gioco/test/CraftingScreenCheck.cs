using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Building;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Net;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-216, dalla scena principale coi dati veri e la cartella di prova, da soli (decide questo PC): la schermata della Fucina
/// mostra le ricette come riquadri con l'icona del prodotto e il nome, spenti quelli che non si possono fare; scelta una ricetta, gli
/// ingredienti con l'icona e «posseduti/richiesti», in rosso dove mancano, e il danno confrontato con l'arma indossata. Lavorando, il
/// prodotto va nel deposito della Fucina, non nello zaino né a terra; col controller (eventi veri) si sceglie la pila del deposito e
/// «Nello zaino» la mette nello zaino. Col deposito pieno la lavorazione non parte e si legge «Il deposito è pieno»; Esc chiude. SNZ-253: i
/// riquadri e i posti delle icone hanno la stessa misura; le schede sono «Tutto» e le categorie dei dati, e RB passa alla scheda dopo.
/// </summary>
public static class CraftingScreenCheck
{
    private const string CampaignName = "Prova SNZ-216";
    private static readonly StructureId Forge = new("forge");
    private static readonly ItemId Ore = new("iron_ore");
    private static readonly ItemId Sword = new("iron_sword");
    private static readonly ItemId Helmet = new("iron_helmet");
    private static readonly ItemId Coin = new("coin");
    private static readonly RecipeId HelmetRecipe = new("iron_helmet");
    private static readonly RecipeId SwordRecipe = new("forged_sword");
    private static readonly RecipeId PlateRecipe = new("iron_breastplate");

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var probe = await Start(host, mainScene);
        var content = probe.Simulation!.Content;
        var memberId = probe.Session.MemberId;
        Stop(host, probe);

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaignId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(campaignId, CampaignName, "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(memberId, "Prova"), "Prova", new RaceId("human"), new ClassId("warrior"), new JobId("blacksmith"), new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);

        var main = await Start(host, mainScene);
        Localization.SetLanguage("it", persist: false);
        main.ContinueCampaign(campaignId);
        await Frames(host, 2);
        if (main.Crafting is not { } screen || main.Inventory?.Carried is not { } carried || main.World.GetChild(0) is not TestPlay)
        {
            failures.Add("schermata della fucina: con «Continua» la scena non ha la schermata della lavorazione o il personaggio");
            Stop(host, main);
            return failures;
        }

        var rules = new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid);
        var inventory = carried.Inventory;
        Clear(inventory);
        rules.Add(inventory, Sword, 1);
        if (!rules.Equip(inventory, inventory.Slots.ToList().FindIndex(pile => pile?.ItemId == Sword), carried.Equipment, carried.CharacterClass).IsSuccess)
        {
            failures.Add("schermata della fucina: la spada di ferro non si indossa");
        }

        rules.Add(inventory, Ore, 3);

        // SNZ-230: l'ospite lavora solo a una struttura costruita e vicina: la Fucina è sul lotto 18_38 e il personaggio ci sta sopra.
        var play = (TestPlay)main.World.GetChild(0);
        var plot = Plots.Of(play.Places!.Level!.Plan.Markers).Single(one => Plots.IdOf(one) == "18_38");
        play.GetNode<MatchSync>("Match").BaseCamp!.Built.Replace([new BuiltStructure("18_38", Forge)]);
        play.Player.PutBack(play.Places.Level.ToGlobal(new Vector3(plot.X, 0f, plot.Z)));
        await Frames(host, 3);
        screen.Open(Forge);
        await Frames(host, 2);

        // Commento 2468 di SNZ-253: con la fucina aperta i quattro posti rapidi dell'HUD non si vedono; tornano alla chiusura (più sotto).
        if (play.Hud.Rombo.Visible)
        {
            failures.Add("schermata della fucina: aperta, il rombo dei posti rapidi dell'HUD si vede ancora");
        }

        // E non si vedono la barra della vita e, sotto, quella della stamina (la colonna Bars dell'HUD).
        if (play.Hud.Bars.Visible)
        {
            failures.Add("schermata della fucina: aperta, la barra della vita e della stamina dell'HUD si vede ancora");
        }

        // Le ricette: un riquadro per ricetta, con l'icona del prodotto e il nome; spente quelle che coi tre minerali non si fanno.
        var recipes = content.Recipes.All.Where(recipe => recipe.StructureId == Forge).ToList();
        if (screen.RecipeButtons.Count != recipes.Count || screen.RecipeButtons.Any(tile => CraftingScreen.IconOf(tile).Texture is null || CraftingScreen.NameOf(tile).Text.Length == 0))
        {
            failures.Add($"schermata della fucina: {screen.RecipeButtons.Count} riquadri per {recipes.Count} ricette, senza icona o nome: {string.Join(", ", screen.RecipeButtons.Where(tile => CraftingScreen.IconOf(tile).Texture is null || CraftingScreen.NameOf(tile).Text.Length == 0).Select(tile => tile.Name))}");
        }

        // SNZ-253: ogni riquadro ha la stessa misura e l'icona nello stesso posto quadrato, la spada (1×2) come l'elmo (1×1) e l'arco (2×1).
        var sizes = screen.RecipeButtons.Select(tile => (Tile: tile.Size, Icon: CraftingScreen.IconOf(tile).Size)).Distinct().ToList();
        if (sizes.Count != 1 || sizes[0].Icon.X != sizes[0].Icon.Y || sizes[0].Icon.X <= 0)
        {
            failures.Add($"schermata della fucina: i riquadri delle ricette non hanno tutti la stessa misura col posto dell'icona quadrato: {string.Join(", ", screen.RecipeButtons.Select(tile => $"{tile.Name} {tile.Size} icona {CraftingScreen.IconOf(tile).Size}"))}");
        }

        // SNZ-253: le schede, «Tutto» e le categorie della Fucina dai dati; «Armi» tiene solo le armi, e RB passa alla scheda dopo.
        var forgeCategories = content.Structures.Get(Forge).Categories;
        var titles = Enumerable.Range(0, screen.CategoryTabs.TabCount).Select(screen.CategoryTabs.GetTabTitle).ToList();
        if (screen.Categories.Count != forgeCategories.Count + 1 || screen.Category is not null || titles.FirstOrDefault() != "Tutto" || !titles.Contains("Armi") || !titles.Contains("Armature"))
        {
            failures.Add($"schermata della fucina: le schede sono «{string.Join(" | ", titles)}», scelta {screen.Category ?? "Tutto"}");
        }

        screen.ShowCategory("weapons");
        await Frames(host, 1);
        var weapons = recipes.Where(recipe => recipe.Category == "weapons").Select(recipe => recipe.Id.Value).ToList();
        if (!screen.RecipeButtons.Select(tile => tile.Name.ToString()).SequenceEqual(weapons))
        {
            failures.Add($"schermata della fucina: la scheda Armi mostra {string.Join(", ", screen.RecipeButtons.Select(tile => tile.Name))}, non {string.Join(", ", weapons)}");
        }

        screen.RecipeButtons.FirstOrDefault()?.GrabFocus();
        await Send(host, Button(JoyButton.RightShoulder));
        await Frames(host, 1);
        if (screen.Category != "armor" || screen.RecipeButtons.Any(tile => recipes.Single(recipe => recipe.Id.Value == tile.Name).Category != "armor")
            || screen.Selected is not { } armorChosen || recipes.Single(recipe => recipe.Id == armorChosen).Category != "armor")
        {
            failures.Add($"schermata della fucina: con RB dalla scheda Armi si va a {screen.Category}, con {string.Join(", ", screen.RecipeButtons.Select(tile => tile.Name))} e scelta {screen.Selected}");
        }

        screen.ShowCategory(null);
        await Frames(host, 1);

        var helmetTile = screen.RecipeButtonOf(HelmetRecipe);
        var plateTile = screen.RecipeButtonOf(PlateRecipe);
        if (helmetTile is null || plateTile is null || CraftingScreen.IsDimmed(helmetTile) || !CraftingScreen.IsDimmed(plateTile) || CraftingScreen.NameOf(helmetTile).Text != "Elmo di ferro")
        {
            failures.Add($"schermata della fucina: coi 3 minerali l'elmo («{(helmetTile is null ? "-" : CraftingScreen.NameOf(helmetTile).Text)}») si accende e la corazza è spenta ({(plateTile is null ? "-" : CraftingScreen.IsDimmed(plateTile))})");
        }

        // Gli ingredienti, con l'icona e posseduti/richiesti, in rosso dove mancano; il danno confrontato con l'arma indossata.
        screen.Select(SwordRecipe);
        await Frames(host, 1);
        var missing = screen.IngredientLabels.SingleOrDefault();
        var ingredientSizes = screen.IngredientIcons.Select(icon => icon.Size).Distinct().ToList();
        var compare = screen.CompareLabels.SingleOrDefault();
        if (missing is not { Text: "Minerale di ferro 3/4", ThemeTypeVariation: var red } || red != "ErrorLabel" || screen.IngredientIcons.Any(icon => icon.Texture is null) || !screen.CraftButton.Disabled)
        {
            failures.Add($"schermata della fucina: la spada forgiata mostra «{missing?.Text}» ({missing?.ThemeTypeVariation}), icone {screen.IngredientIcons.Count(icon => icon.Texture is not null)}, «Lavora» spento {screen.CraftButton.Disabled}");
        }

        if (ingredientSizes.Count != 1 || ingredientSizes[0].X != ingredientSizes[0].Y)
        {
            failures.Add($"schermata della fucina: le icone degli ingredienti non stanno in posti quadrati uguali: {string.Join(", ", ingredientSizes)}");
        }

        if (compare?.Text != "Danno 9 · indossi 6 (+3)" || screen.ProductIcon.Texture is null || screen.ProductName.Text != "Spada forgiata")
        {
            failures.Add($"schermata della fucina: il prodotto «{screen.ProductName.Text}» si confronta con l'arma indossata: «{compare?.Text}»");
        }

        screen.Select(HelmetRecipe);
        await Frames(host, 1);
        if (screen.IngredientLabels.SingleOrDefault() is not { Text: "Minerale di ferro 3/3", ThemeTypeVariation: var ok } || ok != "ValueLabel" || screen.CraftButton.Disabled)
        {
            failures.Add($"schermata della fucina: l'elmo mostra «{screen.IngredientLabels.SingleOrDefault()?.Text}» e «Lavora» spento {screen.CraftButton.Disabled}");
        }

        // Lavorare: il prodotto va nel deposito, non nello zaino né a terra.
        screen.CraftButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(host, 2);
        var forge = screen.Work!.Stores!.Of(Forge)!;
        if (screen.MessageLabel.Text != "Pronto: Elmo di ferro è nel deposito" || Count(forge, Helmet) != 1 || Count(inventory, Helmet) != 0 || Count(inventory, Ore) != 0 || screen.StoreGrid.Tiles.Count != 1)
        {
            failures.Add($"schermata della fucina: lavorato l'elmo, «{screen.MessageLabel.Text}», nel deposito {Count(forge, Helmet)} ({screen.StoreGrid.Tiles.Count} a schermo), nello zaino {Count(inventory, Helmet)} elmi e {Count(inventory, Ore)} minerali");
        }

        // Col controller: la pila del deposito si prende con A, poi «Nello zaino» con A.
        var slot = forge.Slots.ToList().FindIndex(pile => pile?.ItemId == Helmet);
        if (slot >= 0)
        {
            screen.StoreGrid.Cells[slot].GrabFocus();
            await Send(host, Button(JoyButton.A));
            screen.TakeButton.GrabFocus();
            await Send(host, Button(JoyButton.A));
            await Frames(host, 2);
        }

        if (Count(forge, Helmet) != 0 || Count(inventory, Helmet) != 1 || screen.MessageLabel.Text != "Nello zaino" || screen.BagGrid.Tiles.Count != 1)
        {
            failures.Add($"schermata della fucina: col controller dal deposito allo zaino, nel deposito {Count(forge, Helmet)}, nello zaino {Count(inventory, Helmet)} («{screen.MessageLabel.Text}», {screen.BagGrid.Tiles.Count} pile a schermo)");
        }

        // Il deposito pieno: la lavorazione non parte.
        for (var cell = 0; cell < forge.Slots.Count; cell++)
        {
            forge.Set(cell, new ItemPile(Guid.NewGuid(), Coin, 1));
        }

        rules.Add(inventory, Ore, 3);
        screen.Select(SwordRecipe);
        screen.Select(HelmetRecipe);
        await Frames(host, 1);
        screen.CraftButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(host, 2);
        if (screen.MessageLabel.Text != "Il deposito è pieno" || Count(inventory, Ore) != 3 || Count(forge, Helmet) != 0)
        {
            failures.Add($"schermata della fucina: col deposito pieno «{screen.MessageLabel.Text}», minerali {Count(inventory, Ore)}, elmi nel deposito {Count(forge, Helmet)}");
        }

        await Send(host, new InputEventKey { Keycode = Key.Escape, Pressed = true });
        if (screen.Visible)
        {
            failures.Add("schermata della fucina: Esc non la chiude");
        }

        await Frames(host, 2);
        // SNZ-384: la Fucina sta al campo base, dove la classe non vale e il rombo dei posti rapidi non c'è: chiusa la schermata, torna solo dove vale.
        if (play.Hud.Rombo.Visible != play.PlayerCombat.HasClassKit)
        {
            failures.Add($"schermata della fucina: chiusa, il rombo dei posti rapidi dell'HUD si vede {play.Hud.Rombo.Visible}, atteso {play.PlayerCombat.HasClassKit}, come la classe in quel luogo");
        }

        if (!play.Hud.Bars.Visible)
        {
            failures.Add("schermata della fucina: chiusa, la barra della vita e della stamina dell'HUD non torna");
        }

        Clear(forge);
        Stop(host, main);
        return failures;
    }

    private static int Count(CharacterInventory container, ItemId item) => container.Slots.Where(pile => pile?.ItemId == item).Sum(pile => pile!.Quantity);

    private static void Clear(CharacterInventory container)
    {
        for (var cell = 0; cell < container.Slots.Count; cell++)
        {
            container.Set(cell, null);
        }
    }

    private static InputEventJoypadButton Button(JoyButton button) => new() { Device = 0, ButtonIndex = button, Pressed = true };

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
            case InputEventJoypadButton joy:
                joy.Pressed = false;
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
