using System.Linq;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Characters;
using Sanzen.Gameplay;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Boot;

/// <summary>La bacheca della gilda nella scena di gioco (SNZ-368): la schermata, chiusa, la consegna dalla segretaria e il diario piccolo dell'HUD.</summary>
public partial class Main
{
    // Gli incarichi pronti del personaggio di questo PC, per il dialogo della segretaria (e il fatto quest_ready).
    private QuestTurnIns? _questTurnIns;

    /// <summary>La schermata della bacheca della gilda (SNZ-368), che si apre con E sul suo marcatore; <c>null</c> senza personaggio.</summary>
    public QuestBoardScreen? QuestBoard => World.GetChildCount() > 0 ? World.GetChild(0).GetNodeOrNull<QuestBoardScreen>("QuestBoardScreen") : null;

    /// <summary>
    /// La schermata della bacheca, chiusa, la consegna degli incarichi nel dialogo della segretaria e il diario dell'HUD per il personaggio di questo
    /// PC: leggono il diario che dice chi decide, e lo zaino per le raccolte. Il diario si chiede subito, così l'HUD mostra le quest già prese.
    /// </summary>
    private void ShowQuests()
    {
        _questTurnIns = null;
        if (Simulation is not { } simulation || _match?.Quests is not { } quests || World.GetChildCount() == 0 || World.GetChild(0) is not TestPlay testPlay)
        {
            return;
        }

        int Held(ItemId item) => _carried?.Inventory.Slots.Where(pile => pile?.ItemId == item).Sum(pile => pile!.Quantity) ?? 0;
        ControlDevice Device() => testPlay.Player is PlayerController { Devices: var devices } ? devices.Active : ControlDevice.KeyboardMouse;
        var screen = GameScenes.Instantiate<QuestBoardScreen>(QuestBoardScreen.Scene);
        screen.Setup(simulation.Content, quests, Held, Device);
        testPlay.AddChild(screen);
        var diary = GameScenes.Instantiate<QuestDiary>(QuestDiary.Scene);
        testPlay.AddChild(diary);
        diary.Setup(simulation.Content, quests, Held, text => testPlay.Toasts.Show(new ToastLine(null, text)));
        var turnIns = _questTurnIns = new QuestTurnIns(simulation.Content, quests, Held);
        if (Dialogue is { } dialogue)
        {
            dialogue.TurnIns = turnIns;
        }

        if (_match.Items is { } items)
        {
            items.InventoryChanged += screen.OnInventoryChanged;
            items.InventoryChanged += diary.OnInventoryChanged;
            items.InventoryChanged += turnIns.OnInventoryChanged;
            testPlay.TreeExiting += () =>
            {
                items.InventoryChanged -= screen.OnInventoryChanged;
                items.InventoryChanged -= diary.OnInventoryChanged;
                items.InventoryChanged -= turnIns.OnInventoryChanged;
            };
        }

        // Aperta la bacheca, come con la lavorazione, non si vedono il rombo, le barre e le abilità dell'HUD, né il diario, che la bacheca ripete.
        var hud = testPlay.Hud;
        var covered = hud.RomboCovered;
        hud.RomboCovered = () => (covered?.Invoke() ?? false) || (IsInstanceValid(screen) && screen.Visible);
        screen.VisibilityChanged += () =>
        {
            if (IsInstanceValid(hud))
            {
                hud.Bars.Visible = !screen.Visible;
            }

            diary.Covered = screen.Visible;
        };
        quests.RequestLook();
    }
}
