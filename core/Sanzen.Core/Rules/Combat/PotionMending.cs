using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// La cura di una pozione che arriva un po' per volta (SNZ-383): finito di bere, i punti della pozione arrivano a pezzi uguali, uno ogni
/// <c>potionHealTickSeconds</c>, per <c>potionHealSeconds</c> (in <c>parametri.json</c>); in tutto, quelli della pozione, fino alla vita massima.
/// Ogni pezzo reso si pubblica (<see cref="CombatantHealed"/>). Due pozioni di fila curano insieme, ognuna coi suoi tempi. Un colpo non la ferma;
/// da KO o da morti finisce, e il resto si perde. La decide chi decide: l'ospite, o da soli questo PC; gli altri vedono la vita che sale.
/// </summary>
public sealed class PotionMending
{
    // Un istante: un pezzo che cade alla fine del passo vale ancora.
    private const double Instant = 1e-6;

    private readonly List<Flow> _flows = [];

    /// <summary>Se una cura sta arrivando.</summary>
    public bool IsMending => _flows.Count > 0;

    /// <summary>I punti che devono ancora arrivare.</summary>
    public int Pending
    {
        get
        {
            var pending = 0;
            foreach (var flow in _flows)
            {
                pending += flow.Amount - Given(flow.Amount, flow.Ticks, flow.Done);
            }

            return pending;
        }
    }

    /// <summary>In quanti pezzi arriva una cura di <paramref name="seconds"/> secondi, uno ogni <paramref name="tickSeconds"/>: almeno uno.</summary>
    public static int TicksOf(double seconds, double tickSeconds) =>
        tickSeconds > 0 ? Math.Max(1, (int)Math.Round(seconds / tickSeconds, MidpointRounding.AwayFromZero)) : 1;

    /// <summary>
    /// Quanti punti porta il pezzo <paramref name="tick"/> (da 1) di una cura di <paramref name="amount"/> punti in <paramref name="ticks"/> pezzi: la
    /// differenza fra le parti intere, così che la somma sia proprio <paramref name="amount"/>.
    /// </summary>
    public static int Share(int amount, int ticks, int tick) => Given(amount, ticks, tick) - Given(amount, ticks, tick - 1);

    /// <summary>
    /// Comincia una cura di <paramref name="amount"/> punti: dopo <paramref name="delaySeconds"/> secondi (il bere), in <paramref name="seconds"/> secondi,
    /// un pezzo ogni <paramref name="tickSeconds"/>, detto a <paramref name="publish"/>.
    /// </summary>
    public void Begin(int amount, double delaySeconds, double seconds, double tickSeconds, Action<IDomainEvent> publish)
    {
        ArgumentNullException.ThrowIfNull(publish);
        ArgumentOutOfRangeException.ThrowIfNegative(delaySeconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tickSeconds);
        if (amount <= 0)
        {
            return;
        }

        var ticks = TicksOf(seconds, tickSeconds);
        _flows.Add(new Flow(amount, ticks, seconds / ticks, publish) { NextIn = delaySeconds + (seconds / ticks) });
    }

    /// <summary>Le cure in arrivo finiscono, e il resto si perde (da KO o da morti).</summary>
    public void Stop() => _flows.Clear();

    /// <summary>
    /// Passano <paramref name="deltaSeconds"/> secondi su <paramref name="owner"/>: arrivano i pezzi che toccano. Lo fa <see cref="Combatant.Tick"/>; le
    /// prove col motore lo chiamano da sé, per far passare il tempo della cura e non quello del resto del combattimento.
    /// </summary>
    public void Tick(double deltaSeconds, Combatant owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        if (_flows.Count == 0 || !(deltaSeconds > 0))
        {
            return;
        }

        for (var index = _flows.Count - 1; index >= 0; index--)
        {
            var flow = _flows[index];
            flow.NextIn -= deltaSeconds;
            while (flow.NextIn <= Instant && flow.Done < flow.Ticks)
            {
                flow.Done++;
                var restored = owner.Health.Restore(Share(flow.Amount, flow.Ticks, flow.Done));
                if (restored > 0)
                {
                    flow.Publish(new CombatantHealed(owner.Id, restored, owner.Health.Current));
                }

                flow.NextIn += flow.TickSeconds;
            }

            if (flow.Done >= flow.Ticks)
            {
                _flows.RemoveAt(index);
            }
        }
    }

    private static int Given(int amount, int ticks, int done) => (int)((long)amount * Math.Clamp(done, 0, ticks) / ticks);

    private sealed class Flow(int amount, int ticks, double tickSeconds, Action<IDomainEvent> publish)
    {
        public int Amount { get; } = amount;

        public int Ticks { get; } = ticks;

        public double TickSeconds { get; } = tickSeconds;

        public Action<IDomainEvent> Publish { get; } = publish;

        public int Done { get; set; }

        public double NextIn { get; set; }
    }
}
