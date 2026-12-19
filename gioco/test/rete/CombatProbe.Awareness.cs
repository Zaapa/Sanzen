using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Rules.Ai;
using Foe = Sanzen.Gameplay.Enemies.Enemy;

namespace Sanzen.Tests.Net;

/// <summary>
/// L'icona dell'attenzione in rete (SNZ-234), nella partita dei nemici, prima del nemico che insegue Dario: l'ospite fa nascere un nemico
/// girato dall'altra parte, lontano da tutti, e gli fa sentire un rumore davanti a sé. Dario, che non lo fa pensare, vede la sua icona
/// comparire e crescere col segno «sta per notarci», e ogni valore che vede è uno di quelli che l'ospite ha deciso (lo stesso segno e lo
/// stesso riempimento, dal byte dello stato del nemico). Poi l'ospite lo toglie.
/// </summary>
public partial class CombatProbe
{
    // Il nemico che sente, girato verso −Z, a 7 m davanti a Dario e lontano dall'ospite; il rumore davanti a lui.
    private static readonly Vector3 ListenerAt = new(-8f, 0f, -9f);
    private static readonly Vector3 NoiseAt = new(-8f, 0f, -11f);

    // Quanti valori diversi dell'icona che cresce deve vedere Dario.
    private const int GrowingSteps = 4;

    private async Task HearOnTheHost()
    {
        var content = _main.Simulation!.Content;
        var species = content.Species.All[0];
        var listener = Play!.Enemies.Spawn!(Foe.DetailOf(species.Id, species.Stages[0].Id, System.Guid.NewGuid()), ListenerAt, 0f);
        if (listener is null)
        {
            Check(false, "il nemico che sente non nasce");
            return;
        }

        listener.Home = ListenerAt;
        listener.Patrol = [];
        listener.Tactics = null;
        var entity = Match.Entities.First(pair => pair.Value == listener).Key;
        await Delay(1);
        Check(listener.Memory.Mode == AiMode.Idle && listener.Awareness == Awareness.None, $"calmo, il nemico che sente non ha l'icona ({listener.Memory.Mode}, {listener.Awareness}; lui in {listener.GlobalPosition}, giocatori {string.Join(" ", Fighters.All.Select(each => each.Position))})");
        Step("a-nato", entity.ToString(CultureInfo.InvariantCulture));
        await WaitStep("a-calmo");

        // Da qui, ogni valore che l'icona prende sull'ospite.
        var decided = new HashSet<byte>();
        void Record() => decided.Add(listener.Awareness.Pack());
        Record();
        GetTree().PhysicsFrame += Record;
        Play.Enemies.Hear(NoiseAt, 10);
        var seen = await WaitStep("a-sentito");
        GetTree().PhysicsFrame -= Record;
        List<byte> bytes = seen.Length == 0 ? [] : seen.Split(',').Select(each => byte.Parse(each, CultureInfo.InvariantCulture)).ToList();
        Check(bytes.Count > 0 && bytes.All(decided.Contains),
            $"Dario vede solo icone decise dall'ospite (visti {seen}; decisi {string.Join(",", decided.Order())})");
        Match.RemoveEntity(listener);
        Step("a-tolto");
    }

    private async Task SeeHeardOnDario()
    {
        var entity = int.Parse(await WaitStep("a-nato"), CultureInfo.InvariantCulture);
        await WaitUntil(() => Match.Entities.GetValueOrDefault(entity) is Foe, 5);
        if (Match.Entities.GetValueOrDefault(entity) is not Foe listener)
        {
            Check(false, "il nemico che sente non compare");
            Step("a-calmo");
            Step("a-sentito", string.Empty);
            await WaitStep("a-tolto");
            return;
        }

        Check(!listener.IsDeciding && listener.Awareness == Awareness.None, $"qui non pensa e, calmo, non ha l'icona ({listener.IsDeciding}, {listener.Awareness})");
        Play!.Camera.SetLook(Towards(Play.Player.GlobalPosition, listener.GlobalPosition).Yaw, 0f);
        Step("a-calmo");

        // Sente il rumore sull'ospite: qui l'icona compare e cresce, e AwarenessMarks la mostra.
        var seen = new List<byte>();
        var marked = false;
        await WaitUntil(
            () =>
            {
                var now = listener.Awareness.Pack();
                if (seen.Count == 0 || seen[^1] != now)
                {
                    seen.Add(now);
                }

                marked |= Play.Awareness?.Shown.Any(mark => mark.Awareness.Sign == AwarenessSign.Noticing) == true;
                return marked && seen.Select(Awareness.Unpack).Count(each => each.Sign == AwarenessSign.Noticing) >= GrowingSteps;
            },
            10);
        var noticing = seen.Select(Awareness.Unpack).Where(each => each.Sign == AwarenessSign.Noticing).Select(each => each.Fill).ToList();
        Check(marked && noticing.Count >= GrowingSteps && noticing.Zip(noticing.Skip(1)).All(pair => pair.Second > pair.First),
            $"sentito il rumore sull'ospite, qui l'icona compare e cresce ({string.Join(" ", noticing.Select(fill => fill.ToString("0.00", CultureInfo.InvariantCulture)))}; mostrata {marked}; ora {listener.Awareness})");
        Step("a-sentito", string.Join(",", seen.Select(each => each.ToString(CultureInfo.InvariantCulture))));
        await WaitStep("a-tolto");
        Check(await WaitUntil(() => !Match.Entities.ContainsKey(entity), 5), "tolto dall'ospite, il nemico che sente sparisce");
    }
}
