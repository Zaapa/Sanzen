using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Parameters;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// I dettagli di un oggetto nella schermata dell'inventario (T-016): nome, descrizione e valori, presi dalla
/// definizione di <c>oggetti.json</c> e dai testi <c>item.&lt;id&gt;.name</c> e <c>item.&lt;id&gt;.desc</c>.
/// I valori sono il tipo e, se ci sono, il danno (di un'arma), la difesa (la riduzione del danno subito, di
/// un'armatura), la cura e gli effetti a tempo (di una pozione). Il nome dice il grado della pila, danno e difesa ne contano il bonus (SNZ-272),
/// cura ed effetti la forza e la durata (SNZ-282), coi numeri di <c>inventory.grades</c>. Nessuna regola: mostra la definizione che riceve.
/// </summary>
public partial class ItemDetails : VBoxContainer
{
    private const string KindKeyPrefix = "inventory.kind.";

    private ItemDef? _item;
    private int _quantity;
    private ItemGrade _grade;
    private ItemGradeParameters? _grades;

    /// <summary>L'oggetto mostrato, o nessuno.</summary>
    public ItemDef? Item => _item;

    public Label NameLabel => GetNode<Label>("Name");

    public Label DescriptionLabel => GetNode<Label>("Description");

    public Label ValuesLabel => GetNode<Label>("Values");

    public override void _EnterTree() => Localization.LanguageChanged += Refresh;

    public override void _ExitTree() => Localization.LanguageChanged -= Refresh;

    public override void _Ready() => Refresh();

    /// <summary>
    /// Mostra <paramref name="item"/> in una pila da <paramref name="quantity"/> di grado <paramref name="grade"/>, coi bonus di
    /// <paramref name="grades"/> (senza, i valori dei dati), o l'invito a sceglierne uno.
    /// </summary>
    public void ShowItem(ItemDef? item, int quantity, ItemGrade grade = ItemGrade.Common, ItemGradeParameters? grades = null)
    {
        _item = item;
        _quantity = quantity;
        _grade = grade;
        _grades = grades;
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
            NameLabel.Text = string.Empty;
            DescriptionLabel.Text = string.Empty;
            ValuesLabel.Text = string.Empty;
            return;
        }

        var name = ItemText.Name(item.Id, _grade);
        NameLabel.Text = _quantity > 1 ? Fill("inventory.pile", ("item", name), ("quantity", Number(_quantity))) : name;
        DescriptionLabel.Text = Tr(ContentTextKeys.DescriptionKey(ContentTextKeys.ItemType, item.Id.Value));

        var values = new List<string> { Tr(KindKeyPrefix + item.Kind.ToString().ToLowerInvariant()) };
        var damage = _grades?.Damage(item, _grade) ?? item.Damage;
        if (damage > 0)
        {
            values.Add(Fill("inventory.value.damage", ("value", Number(damage))));
        }

        var reduction = _grades?.DamageReduction(item, _grade) ?? item.DamageReduction;
        if (reduction > 0)
        {
            values.Add(Fill("inventory.value.defense", ("value", Number(reduction))));
        }

        var heal = _grades?.PotionHeal(item.Heal, _grade) ?? item.Heal;
        if (heal > 0)
        {
            values.Add(Fill("inventory.value.heal", ("value", Number(heal))));
        }

        values.AddRange(ItemText.Effects(item, _grade, _grades));

        ValuesLabel.Text = string.Join("\n", values);
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private string Fill(string key, params (string Name, string Value)[] values) =>
        TextTemplate.Fill(Tr(key), values.ToDictionary(value => value.Name, value => value.Value));
}
