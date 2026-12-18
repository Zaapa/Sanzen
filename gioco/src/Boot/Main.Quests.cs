using System.Linq;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Boot;

/// <summary>La bacheca della gilda nella scena di gioco (SNZ-368): la schermata, chiusa, e il diario piccolo dell'HUD.</summary>
public partial class Main
{
    /// <summary>
    /// La schermata della bacheca e del bancone della gilda (SNZ-368), che si apre con E sui loro marcatori; <c>null</c> senza personaggio.
    /// </summary>
    public QuestBoardScreen? QuestBoard => World.GetChildCount() > 0 ? World.GetChild(0).GetNodeOrNull<QuestBoardScreen>("QuestBoardScreen") : null;

    /// <summary>
    /// La schermata della bacheca, chiusa, e il diario dell'HUD per il personaggio di questo PC: tutti e due leggono il diario che dice chi decide,
    /// e lo zaino per le raccolte. Il diario si chiede subito, così l'HUD mostra le quest prese già dall'inizio.
    /// </summary>
    private void ShowQuests()
    {
        if (Simulation is not { } simulation || _match?.Quests is not { } quests || World.GetChildCount() == 0 || World.GetChild(0) is not TestPlay testPlay)
        {
            return;
        }

        int Held(ItemId item) => _carried?.Inventory.Slots.Where(pile => pile?.ItemId == item).Sum(pile => pile!.Quantity) ?? 0;
        var screen = GameScenes.Instantiate<QuestBoardScreen>(QuestBoardScreen.Scene);
        screen.Setup(simulation.Content, quests, Held);
        testPlay.AddChild(screen);
        var diary = GameScenes.Instantiate<QuestDiary>(QuestDiary.Scene);
        testPlay.AddChild(diary);
        diary.Setup(simulation.Content, quests, Held, text => testPlay.Toasts.Show(new ToastLine(null, text)));
        if (_match.Items is { } items)
        {
            items.InventoryChanged += screen.OnInventoryChanged;
            items.InventoryChanged += diary.OnInventoryChanged;
            testPlay.TreeExiting += () =>
            {
                items.InventoryChanged -= screen.OnInventoryChanged;
                items.InventoryChanged -= diary.OnInventoryChanged;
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
