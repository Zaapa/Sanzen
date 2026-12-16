using System.Numerics;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Ai;

/// <summary>
/// Il cervello <c>chaser</c> (SNZ-21, ARCHITETTURA §11.3): fermo o di pattuglia; sente un rumore e si mette in allerta, girato da
/// quella parte, poi va a vedere; vede un giocatore davanti a sé, entro <c>senses.sightDistance</c> e senza un muro in mezzo, e lo
/// insegue, e da vicino lo attacca; se lo perde di vista cerca intorno all'ultimo punto in cui l'ha visto; se il giocatore va oltre
/// <c>senses.giveUpDistance</c>, o la ricerca non trova niente, rinuncia e torna al suo posto; chi lo colpisce, però, lo insegue anche più
/// lontano per <c>senses.grudgeSeconds</c> dal colpo. Chi si mette in allerta avvisa i vicini.
/// I tempi e le misure comuni sono in <c>enemies</c> di <c>parametri.json</c>, i sensi nello stadio. Niente stato qui: ciò che ricorda
/// torna in <see cref="AiIntent.Memory"/>.
/// </summary>
/// <param name="enemies">I tempi e le misure dei nemici.</param>
/// <param name="noise">I rumori, per quanto passa un muro.</param>
public sealed class ChaserBrain(EnemyParameters enemies, NoiseParameters noise) : IEnemyBrain
{
    /// <summary>Il nome con cui lo sceglie lo stadio, in <c>brain</c>.</summary>
    public const string Name = "chaser";

    // Cercando si guarda intorno: quattro volte, a un quarto di giro l'una, a questi metri dal punto.
    private const float LookAround = 3f;

    private readonly EnemyParameters _enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
    private readonly NoiseParameters _noise = noise ?? throw new ArgumentNullException(nameof(noise));

    public AiIntent Decide(AiPerception perception, EnemySelf self)
    {
        ArgumentNullException.ThrowIfNull(perception);
        ArgumentNullException.ThrowIfNull(self);
        var memory = self.Memory;
        if (memory.Mode == AiMode.Chase)
        {
            // Chi insegue, se lo colpisce ancora, non lo molla per altri senses.grudgeSeconds; se no il tempo passa.
            var grudge = perception.HurtBy == memory.Target ? self.Senses.GrudgeSeconds : Math.Max(0, memory.GrudgeSeconds - perception.DeltaSeconds);
            return Chase(perception, self, memory with { GrudgeSeconds = grudge });
        }

        // Chi lo colpisce lo fa inseguire, anche da lontano; e chi vede.
        if (Attacker(perception) is { } attacker)
        {
            return Chase(perception, self, new AiMemory(AiMode.Chase, attacker.Position, attacker.Id, GrudgeSeconds: self.Senses.GrudgeSeconds), raisesAlarm: true);
        }

        if (Noticed(perception, self) is { } spotted)
        {
            return Chase(perception, self, new AiMemory(AiMode.Chase, spotted.Position, spotted.Id), raisesAlarm: true);
        }

        var heard = Heard(perception, self);
        return memory.Mode switch
        {
            AiMode.Alert => Alert(perception, self, heard is { } louder ? memory with { Point = louder } : memory),
            AiMode.Investigate => Investigate(perception, self, heard is { } again ? memory with { Point = again } : memory),
            AiMode.Search => heard is { } there
                ? Investigate(perception, self, new AiMemory(AiMode.Investigate, there, Seconds: _enemies.SearchSeconds))
                : Search(perception, self, memory),
            _ when heard is { } noise => Stand(new AiMemory(AiMode.Alert, noise, Seconds: _enemies.AlertSeconds), noise, raisesAlarm: true),
            _ when perception.Alarm is { } alarm => Stand(new AiMemory(AiMode.Alert, alarm, Seconds: _enemies.AlertSeconds), alarm, raisesAlarm: false),
            AiMode.Return => GoHome(self, memory),
            _ => Calm(self, memory),
        };
    }

    // Fermo al suo posto, o di pattuglia fra i suoi punti.
    private AiIntent Calm(EnemySelf self, AiMemory memory)
    {
        if (self.Patrol.Count == 0)
        {
            return IsAt(self.Position, self.Home)
                ? Stand(new AiMemory(AiMode.Idle), null, raisesAlarm: false)
                : Walk(new AiMemory(AiMode.Idle), self.Home);
        }

        var index = memory.Mode == AiMode.Patrol ? memory.PatrolIndex % self.Patrol.Count : 0;
        if (IsAt(self.Position, self.Patrol[index]))
        {
            index = (index + 1) % self.Patrol.Count;
        }

        return Walk(new AiMemory(AiMode.Patrol, PatrolIndex: index), self.Patrol[index]);
    }

    // Girato verso il rumore; finito il tempo, va a vedere.
    private AiIntent Alert(AiPerception perception, EnemySelf self, AiMemory memory)
    {
        var left = memory.Seconds - perception.DeltaSeconds;
        return left > 0
            ? Stand(memory with { Seconds = left }, memory.Point, raisesAlarm: false)
            : Investigate(perception, self, new AiMemory(AiMode.Investigate, memory.Point, Seconds: _enemies.SearchSeconds));
    }

    // Va dove ha sentito; arrivato, cerca lì intorno. Se non ci arriva in enemies.searchSeconds (un ostacolo), cerca dov'è.
    private AiIntent Investigate(AiPerception perception, EnemySelf self, AiMemory memory)
    {
        var left = memory.Seconds - perception.DeltaSeconds;
        var stuck = left <= 0;
        return IsAt(self.Position, memory.Point) || stuck
            ? Stand(new AiMemory(AiMode.Search, stuck ? self.Position : memory.Point, Seconds: _enemies.SearchSeconds), memory.Point, raisesAlarm: false)
            : Walk(memory with { Mode = AiMode.Investigate, Seconds = left }, memory.Point);
    }

    // Insegue chi ha visto: lo attacca se è a portata, lo cerca se lo perde di vista, rinuncia se va troppo lontano (se non l'ha appena colpito).
    private AiIntent Chase(AiPerception perception, EnemySelf self, AiMemory memory, bool raisesAlarm = false)
    {
        if (Find(perception, memory.Target) is not { } target)
        {
            // Uscito, o morto: chi altro vede, se no cerca dove l'ha visto.
            return Noticed(perception, self) is { } other
                ? Chase(perception, self, new AiMemory(AiMode.Chase, other.Position, other.Id), raisesAlarm)
                : Lost(self, memory);
        }

        var distance = Flat(target.Position - self.Position);
        if (distance > self.Senses.GiveUpDistance && memory.GrudgeSeconds <= 0)
        {
            return GoHome(self, new AiMemory(AiMode.Return));
        }

        if (!target.IsInClearView)
        {
            return Lost(self, memory);
        }

        memory = memory with { Point = target.Position };
        return distance <= self.AttackRange
            ? new AiIntent(memory, AiPace.Stand, null, target.Position, target.Id, raisesAlarm)
            : new AiIntent(memory, AiPace.Run, target.Position, null, null, raisesAlarm);
    }

    // Perso di vista: cerca intorno all'ultimo punto, correndo fin lì.
    private AiIntent Lost(EnemySelf self, AiMemory memory)
    {
        var search = new AiMemory(AiMode.Search, memory.Point, Seconds: _enemies.SearchSeconds);
        return IsAt(self.Position, memory.Point)
            ? Stand(search, memory.Point, raisesAlarm: false)
            : new AiIntent(search, AiPace.Run, memory.Point, null, null, false);
    }

    // Va al punto e si guarda intorno, per i secondi della ricerca; finiti, anche se non ci è arrivato, torna.
    private AiIntent Search(AiPerception perception, EnemySelf self, AiMemory memory)
    {
        var left = memory.Seconds - perception.DeltaSeconds;
        if (left <= 0)
        {
            return GoHome(self, new AiMemory(AiMode.Return));
        }

        if (!IsAt(self.Position, memory.Point))
        {
            return Walk(memory with { Seconds = left }, memory.Point);
        }

        var quarter = (int)(4 * (1 - (left / _enemies.SearchSeconds)));
        var turn = quarter * MathF.PI / 2;
        var look = memory.Point + new Vector3(MathF.Sin(turn) * LookAround, 0f, MathF.Cos(turn) * LookAround);
        return Stand(memory with { Seconds = left }, look, raisesAlarm: false);
    }

    // Torna al suo posto; arrivato, è di nuovo calmo.
    private AiIntent GoHome(EnemySelf self, AiMemory memory) =>
        IsAt(self.Position, self.Home) ? Calm(self, new AiMemory(AiMode.Idle)) : Walk(memory with { Mode = AiMode.Return }, self.Home);

    // Chi vede adesso: il più vicino davanti a sé, entro la vista, senza un muro in mezzo.
    private static SensedPlayer? Noticed(AiPerception perception, EnemySelf self)
    {
        SensedPlayer? nearest = null;
        var best = double.MaxValue;
        for (var index = 0; index < perception.Players.Count; index++)
        {
            var player = perception.Players[index];
            var distance = Flat(player.Position - self.Position);
            if (player.IsInClearView && distance < best && Sight.Covers(self.Senses, self.Position, self.Yaw, player.Position))
            {
                (nearest, best) = (player, distance);
            }
        }

        return nearest;
    }

    // Chi l'ha appena colpito, se si sa dov'è.
    private static SensedPlayer? Attacker(AiPerception perception) => perception.HurtBy is { } id ? Find(perception, id) : null;

    // Il rumore più vicino fra quelli che gli arrivano.
    private Vector3? Heard(AiPerception perception, EnemySelf self)
    {
        Vector3? nearest = null;
        var best = float.MaxValue;
        for (var index = 0; index < perception.Noises.Count; index++)
        {
            var heard = perception.Noises[index];
            var distance = Vector3.DistanceSquared(heard.Position, self.Position);
            if (distance < best && Noise.Reaches(heard, self.Position, self.Senses.Hearing, _noise))
            {
                (nearest, best) = (heard.Position, distance);
            }
        }

        return nearest;
    }

    private static SensedPlayer? Find(AiPerception perception, Guid id)
    {
        for (var index = 0; index < perception.Players.Count; index++)
        {
            if (perception.Players[index].Id == id)
            {
                return perception.Players[index];
            }
        }

        return null;
    }

    private bool IsAt(Vector3 position, Vector3 point) => Flat(point - position) <= _enemies.ArriveDistance;

    private static AiIntent Walk(AiMemory memory, Vector3 to) => new(memory, AiPace.Walk, to, null, null, false);

    private static AiIntent Stand(AiMemory memory, Vector3? lookAt, bool raisesAlarm) => new(memory, AiPace.Stand, null, lookAt, null, raisesAlarm);

    private static double Flat(Vector3 offset) => Math.Sqrt((offset.X * offset.X) + (offset.Z * offset.Z));
}
