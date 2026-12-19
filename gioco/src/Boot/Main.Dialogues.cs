using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Rules.Dialogue;
using Sanzen.Core.Rules.Time;
using Sanzen.Core.Save;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Boot;

/// <summary>I dialoghi degli NPC nella scena di gioco (SNZ-308): la finestra, chiusa, e chi la apre.</summary>
public partial class Main
{
    private const string DialogueScene = "res://scenes/ui/dialogue_screen.tscn";
    private const string ShopPlaceholderKey = "dialogue.shop_placeholder";

    /// <summary>
    /// La finestra dei dialoghi della scena di gioco (SNZ-308), che si apre con E su un NPC; <c>null</c> senza personaggio.
    /// </summary>
    public DialogueScreen? Dialogue => World.GetChildCount() > 0 ? World.GetChild(0).GetNodeOrNull<DialogueScreen>("DialogueScreen") : null;

    /// <summary>
    /// La finestra dei dialoghi per il personaggio <paramref name="local"/> di questo PC, chiusa. I fatti di chi parla sono i suoi e
    /// l'ora di adesso; «Apri il negozio», finché il negozio non c'è, lo dice con un avviso.
    /// </summary>
    private void ShowDialogue(CampaignCharacter local)
    {
        if (Simulation is not { } simulation || World.GetChildCount() == 0 || World.GetChild(0) is not TestPlay testPlay)
        {
            return;
        }

        var calendar = simulation.State.Calendar;
        var (rules, effects) = GameComposition.Dialogues(simulation.Content, npc =>
        {
            if (IsInstanceValid(testPlay))
            {
                var name = TranslationServer.Translate(ContentTextKeys.NameKey(ContentTextKeys.MerchantType, npc.Value)).ToString();
                var text = TextTemplate.Fill(TranslationServer.Translate(ShopPlaceholderKey).ToString(), new Dictionary<string, string> { ["name"] = name });
                testPlay.Toasts.Show(new ToastLine(null, text));
            }
        });
        var screen = GameScenes.Instantiate<DialogueScreen>(DialogueScene);
        screen.Setup(rules, () => new DialogueFacts(calendar.MinuteOfDay / GameCalendar.MinutesPerHour, local.Job, _carried?.CharacterClass.Id ?? local.CharacterClass, local.Race,
            _questTurnIns?.Ready().Count ?? 0), effects);
        testPlay.AddChild(screen);
    }
}
