using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Rules.Combat;

namespace Sanzen.Tests.Net;

/// <summary>
/// SNZ-297: le abilità dei posti della classe in rete. Nel primo posto di ogni classe un'abilità di prova, scritta solo nei dati di questa prova (le
/// stesse per ogni processo, così l'ingresso le accetta); nel secondo il turbine vero (SNZ-299), che prova anche Dario nella partita dei nemici
/// (<c>CombatProbe.Whirlwind.cs</c>). Aldo le chiede col controller (dorsale + X), l'ospite decide: ricarica e stamina le tiene lui. Rossa sul codice
/// di prima: senza i posti della classe dorsale + X non usa niente.
/// </summary>
public partial class CombatProbe
{
    private const string DataDirectory = "res://dati";

    // La prima su di sé, con un modificatore, così non colpisce nessuno, con una ricarica lunga. Tutte e due costano quasi tutta la stamina: il turbine
    // qui costa come la prima, così l'ospite, che la stamina la fa tornare, non ne ha ancora abbastanza quando Aldo lo chiede.
    private static readonly AbilityId FirstAbility = new("test_ability_first");
    private static readonly AbilityId SecondAbility = new("whirlwind");
    private const int AbilityCost = 90;
    private const double FirstAbilityCooldown = 30;

    /// <summary>
    /// I dati del gioco con le due abilità di prova nei due posti di ogni classe; nella partita dei nemici (<paramref name="leaps"/>) il primo posto è il
    /// balzo del protettore vero (SNZ-300, <c>CombatProbe.Leap.cs</c>). La classe che tira tiene le sue frecce (SNZ-301). Gli stessi per ogni processo della
    /// stessa partita.
    /// </summary>
    private static IContentSource ContentWithTestAbilities(bool leaps)
    {
        var abilities = JsonNode.Parse(Godot.FileAccess.GetFileAsString($"{DataDirectory}/abilita.json"))!.AsObject();
        abilities["entries"]!.AsArray().Single(entry => entry!["id"]!.GetValue<string>() == SecondAbility.Value)!["staminaCost"] = AbilityCost;
        abilities["entries"]!.AsArray().Add(JsonNode.Parse($$"""
            { "id": "{{FirstAbility.Value}}", "targeting": { "shape": "self" }, "cooldownSeconds": {{FirstAbilityCooldown.ToString(CultureInfo.InvariantCulture)}}, "staminaCost": {{AbilityCost}},
              "effects": [ { "type": "modifier", "stat": "damage", "kind": "add", "value": 1, "durationSeconds": 1 } ] }
            """));

        var classes = JsonNode.Parse(Godot.FileAccess.GetFileAsString($"{DataDirectory}/classi.json"))!.AsObject();
        foreach (var entry in classes["entries"]!.AsArray())
        {
            // SNZ-348: un nodo dell'albero che sblocca un'abilità dei posti la tiene vuota finché non si sblocca; qui le prove vogliono i posti pieni
            // da subito, quindi quei nodi sbloccano l'attacco base, che non sta in un posto.
            foreach (var node in entry!["tree"] is JsonArray tree ? tree.OfType<JsonObject>() : [])
            {
                if (node["effect"] is JsonObject { } effect && effect["type"]?.GetValue<string>() == "ability")
                {
                    effect["ability"] = entry["basicAttack"]!.GetValue<string>();
                }
            }

            if (entry["tags"] is JsonArray tags && tags.Any(tag => tag?.GetValue<string>() == "ranged"))
            {
                continue; // la classe che tira tiene le sue frecce da incoccare (SNZ-301, CombatProbe.Arrows.cs)
            }

            entry["abilities"] = new JsonArray(leaps ? GuardianLeapId.Value : FirstAbility.Value, SecondAbility.Value);
        }

        return MemoryContentSource.FromDirectory(DataDirectory, new Dictionary<string, string> { ["abilita.json"] = abilities.ToJsonString(), ["classi.json"] = classes.ToJsonString() });
    }

    /// <summary>
    /// Sull'ospite: Aldo usa la prima abilità e chiede la seconda senza la stamina che l'ospite gli conta. Qui la stamina non torna da sé; alla fine la
    /// prima si ricarica sull'ospite, la seconda no (non è partita), e la stamina di Aldo è scesa del costo della prima.
    /// </summary>
    private async Task AbilitiesOfAldo(Combatant aldo)
    {
        await WaitStep("aldo-abilita");
        _tireless = false;
        aldo.Stamina?.Refill();
        var lowest = double.MaxValue;
        void Watch() => lowest = Math.Min(lowest, aldo.Stamina?.Current ?? double.MaxValue);
        GetTree().ProcessFrame += Watch;
        Step("abilita-via");
        await WaitStep("aldo-abilita-fatta");
        GetTree().ProcessFrame -= Watch;
        var (first, second, most) = (aldo.Abilities.RemainingCooldown(FirstAbility), aldo.Abilities.RemainingCooldown(SecondAbility), aldo.Stamina?.Definition.Max ?? 0);
        Check(first > FirstAbilityCooldown - 10 && second == 0 && lowest <= most - AbilityCost + 1,
            $"sull'ospite la prima abilità di Aldo si ricarica ({first:0.#} s), la seconda no ({second:0.#} s), e la stamina è scesa a {lowest:0.#} (un costo è {AbilityCost})");
        _tireless = true;
        Step("abilita-vista");
    }

    /// <summary>
    /// Aldo, con la rete lenta: dorsale + X usa la prima abilità, e l'ospite la accetta; F chiede la seconda, che qui non parte senza stamina e lo dice
    /// un avviso, senza chiedere niente all'ospite; con la stamina di qui piena (l'ospite ne conta meno) parte, l'ospite la rifiuta per la stamina, la
    /// stamina e la ricarica tornano com'erano, e l'avviso compare di nuovo.
    /// </summary>
    private async Task ClassAbilitiesUnderTheNet(List<string> refused)
    {
        var combat = Play!.PlayerCombat;
        var pool = Own.Stamina!;
        _tireless = false;
        Step("aldo-abilita");
        await WaitStep("abilita-via");
        pool.Refill();
        await AimAt(DummyAt);
        var (before, uses, signs, shoulder) = (refused.Count, combat.AbilityUses, Play.StaminaRefusals, Play.Camera.Shoulder);
        PadButton(JoyButton.LeftShoulder, true);
        PadButton(JoyButton.X, true);
        PadButton(JoyButton.X, false);
        PadButton(JoyButton.LeftShoulder, false);
        Check(combat.AbilityUses == uses + 1 && !Own.Abilities.IsReady(FirstAbility) && pool.Current <= pool.Definition.Max - AbilityCost + 1 && Play.Camera.Shoulder == shoulder,
            $"dorsale + X: abilità {combat.AbilityUses - uses}, prima pronta {Own.Abilities.IsReady(FirstAbility)}, stamina {pool.Current:0.#}, spalla {Play.Camera.Shoulder} (era {shoulder})");

        // F senza stamina: qui non parte, e non si chiede niente.
        var kept = pool.Current;
        PadKey(Key.F);
        Check(combat.AbilityUses == uses + 1 && Own.Abilities.IsReady(SecondAbility) && pool.Current >= kept && Play.StaminaRefusals == signs + 1,
            $"F senza stamina: abilità {combat.AbilityUses - uses}, seconda pronta {Own.Abilities.IsReady(SecondAbility)}, stamina {kept:0.#} poi {pool.Current:0.#}, avvisi {Play.StaminaRefusals - signs}");

        // La stamina di qui piena, quella dell'ospite no: la seconda parte qui, e l'ospite la rifiuta.
        pool.Refill();
        PadKey(Key.F);
        var begun = (Uses: combat.AbilityUses - uses, Stamina: pool.Current, Ready: Own.Abilities.IsReady(SecondAbility));
        var told = await WaitUntil(() => refused.Count > before, 2);
        await NextFrame();
        Check(begun is { Uses: 2, Ready: false } && told && refused.Skip(before).All(each => each.EndsWith(CombatErrorCodes.NotEnoughStamina, StringComparison.Ordinal)),
            $"la seconda con la stamina piena qui: parte ({begun}), l'ospite la rifiuta ({string.Join(", ", refused.Skip(before))})");
        Check(pool.Current >= pool.Definition.Max - 1 && Own.Abilities.IsReady(SecondAbility) && Play.StaminaRefusals == signs + 2,
            $"rifiutata dall'ospite: stamina {pool.Current:0.#}, seconda pronta {Own.Abilities.IsReady(SecondAbility)}, avvisi {Play.StaminaRefusals - signs}");
        refused.RemoveRange(before, refused.Count - before);
        Step("aldo-abilita-fatta");
        await WaitStep("abilita-vista");
        _tireless = true;

        static void PadButton(JoyButton button, bool pressed)
        {
            Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = button, Pressed = pressed });
            Input.FlushBufferedEvents();
        }

        static void PadKey(Key key)
        {
            foreach (var pressed in new[] { true, false })
            {
                Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = pressed });
                Input.FlushBufferedEvents();
            }
        }
    }
}
