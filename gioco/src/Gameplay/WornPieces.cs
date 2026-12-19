using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Gameplay;

/// <summary>
/// Mostra sul personaggio i pezzi di ciò che indossa (SNZ-209): per ogni oggetto i modelli del suo <c>wear</c> in <c>oggetti.json</c>, sui
/// socket del corpo base, coi loro colori, accanto ai pezzi della classe (<see cref="ClassOutfits"/>). Un pezzo uguale a quello che la classe
/// ha già su quel socket non si ripete: la corazza del guerriero non si vede due volte. Un oggetto senza <c>wear</c> non si vede. I modelli si
/// aprono tutti all'avvio: mentre si gioca non si carica niente. Dalla SNZ-392 anche l'arma in mano: un'arma indossata col suo <c>held</c> dà
/// il suo aspetto all'arma della classe (<see cref="WornWeapon.ShowLook"/>), anche agli altri giocatori, che ricevono gli stessi ID. Nessuna regola.
/// </summary>
public sealed class WornPieces
{
    private const string ModelFolder = "res://asset/modelli/";
    private const string HeldFolder = "res://scenes/visual/";

    private readonly ContentDb _content;
    private readonly Dictionary<string, PackedScene> _models = [];
    private readonly Dictionary<string, PackedScene> _held = [];

    public WornPieces(ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(content);
        _content = content;
        foreach (var model in content.Items.All.SelectMany(item => item.Wear).Select(piece => piece.Model).Distinct())
        {
            var path = $"{ModelFolder}{model}.bbmodel";
            if (ResourceLoader.Exists(path))
            {
                _models.Add(model, GameScenes.Load(path));
            }
            else
            {
                GD.PushError($"[pezzi] {path} non c'è: non si vede addosso a nessuno");
            }
        }

        // SNZ-392: le armi che si vedono in mano al posto di quella della classe.
        foreach (var held in content.Items.All.Select(item => item.Held).OfType<string>().Distinct())
        {
            var path = $"{HeldFolder}{held}.tscn";
            if (ResourceLoader.Exists(path))
            {
                _held.Add(held, GameScenes.Load(path));
            }
            else
            {
                GD.PushError($"[pezzi] {path} non c'è: in mano si vede l'arma della classe");
            }
        }
    }

    /// <summary>Dà a <paramref name="body"/> i pezzi di ciò che indossa <paramref name="equipment"/>. Se li ha già non fa niente: si può richiamare a ogni fotogramma.</summary>
    public void Show(ModularRig body, CharacterEquipment equipment)
    {
        ArgumentNullException.ThrowIfNull(equipment);
        Show(body, equipment.Worn.Select(worn => worn.Pile.ItemId.Value));
    }

    /// <summary>
    /// Dà a <paramref name="body"/> i pezzi degli oggetti <paramref name="worn"/> (gli ID, anche arrivati dalla rete: uno che i dati non hanno
    /// non si vede). Se li ha già non fa niente.
    /// </summary>
    public void Show(ModularRig body, IEnumerable<string>? worn)
    {
        ArgumentNullException.ThrowIfNull(body);
        var items = worn?.ToArray() ?? [];
        if (body.WornItems.SequenceEqual(items) && body.WornClass == body.Outfit?.Class)
        {
            return;
        }

        body.TakeOffPieces();
        body.WornItems = items;
        body.WornClass = body.Outfit?.Class;
        foreach (var id in items)
        {
            if (!_content.Items.TryGet(new ItemId(id), out var item))
            {
                continue;
            }

            foreach (var piece in item.Wear)
            {
                if (!_models.TryGetValue(piece.Model, out var model) || body.Mounted(piece.Socket)?.SceneFilePath == model.ResourcePath)
                {
                    continue;
                }

                if (body.AddPiece(piece.Socket, model) is { } error)
                {
                    GD.PushError($"[pezzi] {id}: {error}");
                }
            }
        }

        HoldWeapon(body, items);
    }

    // SNZ-392: l'arma della classe, quella che va in mano, prende l'aspetto dell'arma indossata che ne dice uno (held); senza, torna la sua.
    private void HoldWeapon(ModularRig body, string[] worn)
    {
        if (body.Outfit is not { } outfit || outfit.Weapons.FirstOrDefault(weapon => weapon.Path.HandBone.StartsWith("hand_", StringComparison.Ordinal)) is not { } weapon)
        {
            return;
        }

        PackedScene? look = null;
        foreach (var id in worn)
        {
            if (_content.Items.TryGet(new ItemId(id), out var item) && item.Slot == EquipmentSlot.Weapon && item.Held is { } held && _held.TryGetValue(held, out var scene))
            {
                look = scene;
                break;
            }
        }

        var (gone, come) = weapon.ShowLook(look ?? weapon.Look);
        if (gone.Count + come.Count > 0)
        {
            outfit.Reshape(gone, come);
        }
    }
}
