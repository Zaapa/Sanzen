using Godot;
using Sanzen.Boot;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Gameplay;

/// <summary>
/// Una pila a terra nel mondo (RF-13): il segnaposto che tutti vedono dove l'oggetto è stato lasciato, col nome
/// e la quantità. La fa nascere e la toglie l'ospite, come ogni entità; la pila non cambia mai: se se ne
/// raccoglie una parte, il resto è un'entità nuova. L'aspetto è un segnaposto finché gli oggetti non hanno il
/// loro modello.
/// </summary>
public partial class GroundItem : Node3D
{
    /// <summary>Il tipo di entità replicata.</summary>
    public const string Kind = "ground_item";

    private const string Scene = "res://scenes/gameplay/ground_item.tscn";

    /// <summary>Che cosa c'è a terra.</summary>
    public ItemPile? Pile { get; private set; }

    /// <summary>
    /// Se se ne legge il nome (SNZ-245): solo a portata d'interazione, dentro l'invito (<see cref="Interactions.ItemsInReach"/>); da
    /// lontano resta l'anello, che luccica. La portata è quella della raccolta, nei dati.
    /// </summary>
    public bool NameShown
    {
        get => Label.Visible;
        set
        {
            if (Label.Visible != value)
            {
                Label.Visible = value;
            }
        }
    }

    public Label3D Label => GetNode<Label3D>("Label");

    /// <summary>Il segnaposto di <paramref name="pile"/>; <c>null</c> senza una pila leggibile.</summary>
    public static GroundItem? Create(ItemPile? pile)
    {
        if (pile is null)
        {
            return null;
        }

        var item = GameScenes.Instantiate<GroundItem>(Scene);
        item.Pile = pile;
        return item;
    }

    public override void _Ready() => ShowText();

    public override void _Notification(int what)
    {
        if (what == NotificationTranslationChanged && IsNodeReady())
        {
            ShowText();
        }
    }

    private void ShowText() => Label.Text = Pile is null ? string.Empty : ItemText.Of(Pile);
}
