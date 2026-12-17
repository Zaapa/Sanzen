using System;
using Godot;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.UI;

/// <summary>
/// Il pannello di un contenitore da cui si prende (SNZ-240): il corpo aperto con <c>interact</c>, e poi una cassa (SNZ-241). Al centro
/// dello schermo, nello stile Forgia e trasparente come l'inventario (tipo <c>InventoryPanel</c>): il titolo, la griglia con ogni pila
/// alla sua icona e alla sua misura (<see cref="InventoryGrid"/>, che qui non si riordina) e «Prendi tutto». Si prende una pila con A,
/// Invio o il doppio clic, o trascinandola fuori, dove chi lo mostra decide (sullo zaino); ogni presa chiede la pila per il suo numero
/// nella lista (<see cref="ContainerGrid.SourceOf"/>), e decide l'ospite. Le pile al loro posto le mette <see cref="ContainerGrid"/>:
/// qui nessuna regola.
/// </summary>
public partial class ContainerPanel : PanelContainer
{
    private static readonly StringName PanelType = "ContainerPanel";
    private static readonly StringName MinRowsName = "min_rows";

    /// <summary>Si chiede la pila numero <c>index</c> della lista del contenitore.</summary>
    public event Action<int>? TakeRequested;

    /// <summary>Si chiede tutto.</summary>
    public event Action? TakeAllRequested;

    public Label Title => GetNode<Label>("Box/Title");

    public InventoryGrid Grid => GetNode<InventoryGrid>("Box/Grid");

    public Button TakeAllButton => GetNode<Button>("Box/TakeAll");

    /// <summary>Le pile a schermo nei loro posti, o <c>null</c> se non si mostra niente.</summary>
    public ContainerGrid? Shown { get; private set; }

    /// <summary>Quante righe ha almeno la griglia, dal tema.</summary>
    public int MinRows => GetThemeConstant(MinRowsName, PanelType);

    public override void _Ready()
    {
        Visible = false;
        Grid.Arranges = false;
        Grid.Activated += slot =>
        {
            if (Shown?.SourceOf(slot) is { } index)
            {
                TakeRequested?.Invoke(index);
            }
        };
        TakeAllButton.Pressed += () =>
        {
            Grid.Release();
            TakeAllRequested?.Invoke();
        };
    }

    /// <summary>Mostra <paramref name="grid"/> col titolo <paramref name="title"/>, al centro dello schermo.</summary>
    public void Open(string title, ContainerGrid grid, ItemRules rules)
    {
        ArgumentNullException.ThrowIfNull(grid);
        Shown = grid;
        Title.Text = title;
        Grid.Setup(rules, grid.Grid);
        Grid.Refresh();
        Visible = true;
        Center();
    }

    /// <summary>Non mostra più niente.</summary>
    public void Close()
    {
        Grid.Release();
        Shown = null;
        Visible = false;
    }

    /// <summary>La pila che copre la cella <paramref name="cell"/>, anche se comincia in un'altra.</summary>
    public ItemPile? PileCovering(int cell) =>
        Shown?.Grid.CoveredBy(cell) is { } anchor ? Shown.Grid.Slots[anchor] : null;

    /// <summary>Il numero nella lista della pila presa, se ce n'è una.</summary>
    public int? HeldSource => Grid.Held is { } held ? Shown?.SourceOf(held) : null;

    /// <summary>Alla misura del suo contenuto, al centro dello schermo.</summary>
    public void Center()
    {
        ResetSize();
        var size = GetCombinedMinimumSize();
        Size = size;
        Position = ((GetParentAreaSize() - size) / 2f).Floor();
    }
}
