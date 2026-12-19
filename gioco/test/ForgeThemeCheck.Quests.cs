using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Guild;
using Sanzen.Net;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

// SNZ-368: la bacheca coi fogli appesi (due presi), un foglio libero in primo piano, un foglio preso in primo piano, il diario piccolo dell'HUD e
// il dialogo della segretaria con un incarico pronto da consegnare.
public static partial class ForgeThemeCheck
{
    private static async Task<List<string>> QuestBoard(Node host, Shots shots, Main main, TestPlay play)
    {
        var failures = new List<string>();
        if (main.QuestBoard is not { } screen || play.GetNodeOrNull<MatchSync>("Match")?.Quests is not { } quests || play.Play is not { } local
            || main.Simulation is not { } simulation || main.Dialogue is not { } talk)
        {
            failures.Add("forgia: la scena non ha la schermata della bacheca o la finestra dei dialoghi");
            return failures;
        }

        screen.Open();
        await Frames(host, 2);
        // Una caccia e una raccolta prese, così la bacheca mostra fogli liberi e presi e il diario due righe.
        var hunt = screen.Shown.FirstOrDefault(each => each.Quest.Kind == QuestKind.Hunt);
        foreach (var notice in new[] { hunt, screen.Shown.FirstOrDefault(each => each.Quest.Kind == QuestKind.Deliver) })
        {
            if (notice is not null)
            {
                quests.RequestTake(notice.Quest.Id);
            }
        }

        await Frames(host, 2);
        screen.Notes.FirstOrDefault()?.GrabFocus();
        await Frames(host, 1);
        failures.AddRange(await Look(host, shots, main, screen, "bacheca", "la bacheca"));
        failures.AddRange(await ControllerFocusIsEmber(host, null, screen, "la bacheca"));

        if (screen.Shown.FirstOrDefault(each => each.Standing == QuestStanding.Free) is { } free)
        {
            screen.OpenNote(free.Quest.Id);
            await Frames(host, 2);
            failures.AddRange(await Look(host, shots, main, screen, "foglio", "il foglio in primo piano"));
            screen.Back();
        }

        if (hunt is not null)
        {
            screen.OpenNote(hunt.Quest.Id);
            await Frames(host, 2);
            failures.AddRange(await Look(host, shots, main, screen, "foglio-preso", "il foglio preso"));
            screen.Back();
        }

        screen.Close();

        // La caccia col conto quasi pieno, e poi pronta: il diario la dice pronta, e la segretaria ha la riga per consegnarla.
        var journals = simulation.State.Quests;
        if (journals.JournalOf(local.CharacterId) is { Active.Count: > 0 } journal)
        {
            var first = journal.Active[0];
            var goal = QuestJournals.GoalOf(simulation.Content.Quests.Get(first.Quest));
            journals.Load(local.CharacterId, journal with { Active = [first with { Count = goal - 1 }, .. journal.Active.Skip(1)] });
            quests.OnCounted([local.CharacterId]);
            await Frames(host, 2);
            failures.AddRange(await Look(host, shots, main, main, "hud-diario", "il diario dell'HUD"));
            journals.Load(local.CharacterId, journal with { Active = [first with { Count = goal }, .. journal.Active.Skip(1)] });
            quests.OnCounted([local.CharacterId]);
            await Frames(host, 2);
        }

        if (!talk.Open("guild_clerk"))
        {
            failures.Add("forgia: il dialogo della segretaria non si apre");
            return failures;
        }

        await Frames(host, 2);
        failures.AddRange(await Look(host, shots, main, talk, "dialogo-segretaria", "il dialogo della segretaria"));
        talk.Close();
        await Frames(host, 2);
        return failures;
    }
}
