using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Rules.Combat;
using Foe = Sanzen.Gameplay.Enemies.Enemy;

namespace Sanzen.Tests.Net;

/// <summary>
/// Gli stati in rete (SNZ-298), nella partita dei nemici, dopo l'icona dell'attenzione: l'ospite fa nascere un nemico girato dall'altra parte, lontano
/// da tutti, e gli mette gli stati con le regole di Sanzen.Core (le abilità che li mettono arrivano con le loro card). Dario, che non decide niente, lo
/// vede in fiamme coi numeri della bruciatura che l'ospite ha deciso, poi congelato e senza più fuoco, poi temprato; e vede sé stesso protetto
/// dall'ospite, con la parola «Protetto» sul colpo preso al suo posto. Poi l'ospite lo toglie.
/// </summary>
public partial class CombatProbe
{
    // Il nemico degli stati, girato verso −Z, a 10 m davanti a Dario e lontano dall'ospite.
    private static readonly Vector3 StatusFoeAt = new(-8f, 0f, -12f);

    private async Task StatusesOnTheHost()
    {
        var simulation = _main.Simulation!;
        var species = simulation.Content.Species.All[0];
        var stage = species.Stages[0];
        var foe = Play!.Enemies.Spawn!(Foe.DetailOf(species.Id, stage.Id, System.Guid.NewGuid()), StatusFoeAt, 0f);
        if (foe is null)
        {
            Check(false, "il nemico degli stati non nasce");
            return;
        }

        (foe.Home, foe.Patrol, foe.Tactics) = (StatusFoeAt, [], null);
        foe.Combatant.Abilities.StartCooldown(stage.Abilities[0], 1000);
        var entity = Match.Entities.First(pair => pair.Value == foe).Key;
        var dario = Fighter(Dario);
        Step("s-nato", $"{entity} {foe.Combatant.Id:D} {Own.Id:D}");
        await WaitStep("s-visto");

        // In fiamme, due colpi da 2; Dario protetto dall'ospite, e un colpo preso al suo posto.
        var health = foe.Combatant.Health.Current;
        var publish = simulation.Events.Publish;
        Check(foe.Combatant.Statuses.Burn(Own, 2, 2.5, 1, publish), "sull'ospite il nemico prende fuoco");
        dario.Statuses.Shelter(Own, 4);
        Damage.Covered(foe.Combatant, dario, publish);
        Step("s-messi");
        var seen = await WaitStep("s-bruciato");
        var told = seen.Split(' ').Where(each => each.Length > 0).Select(each => int.Parse(each, CultureInfo.InvariantCulture)).ToList();
        Check(told.Count > 0 && told.All(each => each <= health && each >= health - 4),
            $"Dario vede la vita del nemico in fiamme come la decide l'ospite (vista {seen}; da {health}, ora {foe.Combatant.Health.Current})");

        // Il ghiaccio spegne il fuoco e lo ferma; sciolto è temprato.
        Check(foe.Combatant.Statuses.Freeze(1.5, simulation.Content.Parameters.Status) == FreezeOutcome.Frozen, "sull'ospite il nemico si congela");
        Step("s-congelato");
        await WaitStep("s-visto-congelato");
        await WaitUntil(() => !foe.Combatant.Statuses.IsFrozen, 5);
        Check(foe.Combatant.Statuses.IsTempered, "sull'ospite, sciolto, il nemico è temprato");
        Step("s-temprato");
        await WaitStep("s-fine");
        Match.RemoveEntity(foe);
        dario.Statuses.EndShelter();
        Step("s-tolto");
    }

    private async Task SeeStatusesOnDario()
    {
        var born = (await WaitStep("s-nato")).Split(' ');
        var (entity, id, host) = (int.Parse(born[0], CultureInfo.InvariantCulture), System.Guid.Parse(born[1]), System.Guid.Parse(born[2]));
        await WaitUntil(() => Match.Entities.GetValueOrDefault(entity) is Foe, 5);
        var combat = Match.Combat!;
        Check(Match.Entities.GetValueOrDefault(entity) is Foe && combat.StatusesOf(id) is { IsAny: false }, "il nemico degli stati compare, senza stati");
        Step("s-visto");

        // In fiamme, coi numeri della bruciatura; e Dario protetto, con la parola sul colpo preso al suo posto.
        await WaitStep("s-messi");
        var lives = new List<int>();
        var (burning, burnNumber, sheltered, coveredWord) = (false, false, false, false);
        await WaitUntil(
            () =>
            {
                if (combat.ToldHealth(id) is { } life && (lives.Count == 0 || lives[^1] != life))
                {
                    lives.Add(life);
                }

                // Ognuno quando c'è: i numeri durano meno di un secondo.
                burning |= combat.StatusesOf(id) is { IsBurning: true };
                burnNumber |= IsNumberShown(id, DamageNumberKind.Burn, 2);
                sheltered |= combat.StatusesOf(Own.Id) is { IsSheltered: true } own && own.ShelteredBy == host;
                coveredWord |= IsNumberShown(Own.Id, DamageNumberKind.Covered, null);
                return burning && burnNumber && sheltered && coveredWord;
            },
            6);
        Check(burning && burnNumber, $"qui il nemico brucia coi numeri della bruciatura decisi dall'ospite (fuoco {burning}, numero {burnNumber})");
        Check(sheltered && coveredWord, $"qui Dario è protetto dall'ospite, con la parola «Protetto» sul colpo preso al suo posto (protetto {sheltered}, parola {coveredWord})");
        Step("s-bruciato", string.Join(" ", lives.Select(each => each.ToString(CultureInfo.InvariantCulture))));

        // Congelato e senza fuoco, poi temprato.
        await WaitStep("s-congelato");
        Check(await WaitUntil(() => combat.StatusesOf(id) is { IsFrozen: true, IsBurning: false }, 5),
            $"qui il nemico è congelato e spento ({combat.StatusesOf(id)?.IsFrozen}, {combat.StatusesOf(id)?.IsBurning})");
        Step("s-visto-congelato");
        await WaitStep("s-temprato");
        Check(await WaitUntil(() => combat.StatusesOf(id) is { IsFrozen: false, IsTempered: true }, 5),
            $"qui il nemico sciolto è temprato ({combat.StatusesOf(id)?.IsFrozen}, {combat.StatusesOf(id)?.IsTempered})");
        Step("s-fine");
        await WaitStep("s-tolto");
        Check(await WaitUntil(() => !Match.Entities.ContainsKey(entity), 5), "tolto dall'ospite, il nemico degli stati sparisce");
    }
}
