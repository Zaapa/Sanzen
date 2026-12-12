using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Localization;

namespace Sanzen.UI;

/// <summary>
/// I dettagli di un oggetto nella schermata dell'inventario (T-016): nome, descrizione e valori, presi dalla
/// definizione di <c>oggetti.json</c> e dai testi <c>item.&lt;id&gt;.name</c> e <c>item.&lt;id&gt;.desc</c>.
/// I valori sono il tipo e, se ci sono, il danno (di un'arma), la difesa (la riduzione del danno subito, di
/// un'armatura) e la cura (di una pozione). Nessuna regola: mostra la definizione che riceve.
/// </summary>
public partial class ItemDetails : VBoxContainer
{
    private const string KindKeyPrefix = "inventory.kind.";

    private ItemDef? _item;
    private int _quantity;

    /// <summary>L'oggetto mostrato, o nessuno.</summary>
    public ItemDef? Item => _item;

    public Label NameLabel => GetNode<Label>("Name");

    public Label DescriptionLabel => GetNode<Label>("Description");

    public Label ValuesLabel => GetNode<Label>("Values");

    public override void _EnterTree() => Localization.LanguageChanged += Refresh;

    public override void _ExitTree() => Localization.LanguageChanged -= Refresh;

    public override void _Ready() => Refresh();

    /// <summary>Mostra <paramref name="item"/> in una pila da <paramref name="quantity"/>, o l'invito a sceglierne uno.</summary>
    public void ShowItem(ItemDef? item, int quantity)
    {
        _item = item;
        _quantity = quantity;
        Refresh();
    }

    private void Refresh()
    {
        if (!IsNodeReady())
        {
            return;
        }

        if (_item is not { } item)
        {
            NameLabel.Text = Tr("inventory.details_none");
            DescriptionLabel.Text = string.Empty;
            ValuesLabel.Text = string.Empty;
            return;
        }

        var name = Tr(ContentTextKeys.NameKey(ContentTextKeys.ItemType, item.Id.Value));
        NameLabel.Text = _quantity > 1 ? Fill("inventory.pile", ("item", name), ("quantity", Number(_quantity))) : name;
        DescriptionLabel.Text = Tr(ContentTextKeys.DescriptionKey(ContentTextKeys.ItemType, item.Id.Value));

        var values = new List<string> { Tr(KindKeyPrefix + item.Kind.ToString().ToLowerInvariant()) };
        if (item.Damage > 0)
        {
            values.Add(Fill("inventory.value.damage", ("value", Number(item.Damage))));
        }

        if (item.DamageReduction > 0)
        {
            values.Add(Fill("inventory.value.defense", ("value", Number(item.DamageReduction))));
        }

        if (item.Heal > 0)
        {
            values.Add(Fill("inventory.value.heal", ("value", Number(item.Heal))));
        }

        ValuesLabel.Text = string.Join("\n", values);
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private string Fill(string key, params (string Name, string Value)[] values) =>
        TextTemplate.Fill(Tr(key), values.ToDictionary(value => value.Name, value => value.Value));
}
