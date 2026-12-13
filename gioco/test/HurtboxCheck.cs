using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Rules.Combat;
using Sanzen.Gameplay;

namespace Sanzen.Tests;

/// <summary>
/// SNZ-103: un bersaglio senza la capsula nel figlio <c>Collision</c> dà un errore che nomina la scena e cosa
/// manca, il gioco non si chiude, e il bersaglio non è colpibile (il combattente non gli si attacca). Tre casi:
/// figlio mancante, figlio senza forma, forma diversa dalla capsula; e uno buono, che resta colpibile.
/// </summary>
public static class HurtboxCheck
{
    public static async Task<List<string>> Run(Node host)
    {
        var failures = new List<string>();
        failures.AddRange(await Case(host, "figlio mancante", null, expectError: "Collision"));
        failures.AddRange(await Case(host, "figlio senza forma", new CollisionShape3D(), expectError: "forma"));
        failures.AddRange(await Case(host, "forma diversa", new CollisionShape3D { Shape = new SphereShape3D() }, expectError: "CapsuleShape3D"));
        failures.AddRange(await Case(host, "capsula", new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.4f, Height = 1.8f } }, expectError: null));
        return failures;
    }

    private static async Task<List<string>> Case(Node host, string name, CollisionShape3D? collision, string? expectError)
    {
        var failures = new List<string>();
        var errors = new List<string>();
        var previous = Hurtbox.ReportError;
        Hurtbox.ReportError = errors.Add;
        var parent = new Node3D { Name = "NemicoDiProva" };
        var hurtbox = new Hurtbox { Name = "Hurtbox" };
        if (collision is not null)
        {
            collision.Name = "Collision";
            hurtbox.AddChild(collision);
        }

        parent.AddChild(hurtbox);
        host.AddChild(parent);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        Hurtbox.ReportError = previous;
        try
        {
            hurtbox.Combatant = new Combatant(System.Guid.NewGuid(), CombatTeam.Enemies, new Sanzen.Core.Rules.Stats.Stats(new Dictionary<Sanzen.Core.Data.Definitions.StatId, double>()));
            var hittable = hurtbox.Combatant is not null;
            if (expectError is null)
            {
                if (errors.Count != 0 || !hittable || hurtbox.Radius <= 0f)
                {
                    failures.Add($"hurtbox ({name}): la capsula buona dà errori ({string.Join("; ", errors)}), non è colpibile o ha misure a zero");
                }
            }
            else if (errors.Count != 1 || !errors[0].Contains("NemicoDiProva") || !errors[0].Contains(expectError) || hittable)
            {
                failures.Add($"hurtbox ({name}): serve un errore che nomina la scena e «{expectError}», e nessun combattente (errori: {string.Join("; ", errors)}; colpibile: {hittable})");
            }
        }
        finally
        {
            host.RemoveChild(parent);
            parent.Free();
        }

        return failures;
    }
}
