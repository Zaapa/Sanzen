using System;
using Godot;
using Sanzen.Core.Save;

namespace Sanzen.UI;

/// <summary>
/// Il primo passo di «Nuova partita» (SNZ-195): il salvataggio, cioè il nome della partita, con un nome proposto
/// (<see cref="NewGame.ProposedName"/>) già scritto e selezionato, che si tiene o si riscrive. «Avanti» (o Invio nel campo)
/// manda <see cref="NextRequested"/> col nome, e chi ospita il menu apre la schermata del personaggio; la partita si scrive
/// solo lì, con «Crea», così tornare indietro non lascia partite a metà. «Indietro», Esc o B tornano al menu.
/// </summary>
public partial class NewGameScreen : VBoxContainer, IMenuScreen
{
    private static readonly StringName CancelAction = "ui_cancel";
    private static readonly StringName UpAction = "ui_up";
    private static readonly StringName DownAction = "ui_down";

    public event Action? Closed;

    /// <summary>«Avanti», col nome della partita come l'ha lasciato la persona.</summary>
    public event Action<string>? NextRequested;

    public LineEdit NameEdit => GetNode<LineEdit>("Name");

    public Button BackButton => GetNode<Button>("Buttons/Back");

    public Button NextButton => GetNode<Button>("Buttons/Next");

    public override void _Ready()
    {
        NameEdit.TextChanged += Fit;
        NameEdit.TextSubmitted += _ => RequestNext();
        BackButton.Pressed += () => Closed?.Invoke();
        NextButton.Pressed += RequestNext;
        RefreshNext();
    }

    // Come nella schermata del personaggio: dal campo si esce al primo colpo, verso i pulsanti o indietro.
    public override void _Input(InputEvent @event)
    {
        if (!IsVisibleInTree() || GetViewport().GuiGetFocusOwner() != NameEdit)
        {
            return;
        }

        if (@event.IsActionPressed(CancelAction))
        {
            GetViewport().SetInputAsHandled();
            Closed?.Invoke();
            return;
        }

        var next = @event.IsActionPressed(DownAction) ? NameEdit.FindNextValidFocus()
            : @event.IsActionPressed(UpAction) ? NameEdit.FindPrevValidFocus()
            : null;
        if (next is not null)
        {
            GetViewport().SetInputAsHandled();
            next.GrabFocus();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (IsVisibleInTree() && @event.IsActionPressed(CancelAction))
        {
            GetViewport().SetInputAsHandled();
            Closed?.Invoke();
        }
    }

    /// <summary>Una partita nuova: il campo riparte dal nome proposto.</summary>
    public void Start(string proposedName)
    {
        NameEdit.Text = proposedName;
        RefreshNext();
    }

    /// <summary>Il focus sul nome, tutto selezionato: scrivendo si sostituisce quello proposto.</summary>
    public void FocusFirst()
    {
        NameEdit.GrabFocus();
        NameEdit.CaretColumn = NameEdit.Text.Length;
        NameEdit.SelectAll();
    }

    // Il campo toglie mentre si scrive i caratteri che il nome salvato non terrebbe; cambiare il testo da qui non fa ripartire TextChanged.
    private void Fit(string text)
    {
        var fitted = NameText.RemoveInvisible(text);
        if (NameEdit.Text != fitted)
        {
            var caret = NameEdit.CaretColumn;
            NameEdit.Text = fitted;
            NameEdit.CaretColumn = Math.Min(caret, fitted.Length);
        }

        RefreshNext();
    }

    private void RefreshNext()
    {
        var available = CampaignStore.IsValidName(NameEdit.Text);
        NextButton.Disabled = !available;
        NextButton.FocusMode = available ? FocusModeEnum.All : FocusModeEnum.None;
    }

    private void RequestNext()
    {
        if (!NextButton.Disabled)
        {
            NextRequested?.Invoke(NameEdit.Text);
        }
    }
}
