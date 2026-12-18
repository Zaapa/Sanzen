using System.Numerics;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Ai;

/// <summary>
/// Il cervello <c>chaser</c> (SNZ-21, ARCHITETTURA §11.3): fermo o di pattuglia; sente un rumore e si mette in allerta, girato da
/// quella parte, poi va a vedere; vede un giocatore davanti a sé, entro <c>senses.sightDistance</c> e senza un muro in mezzo, e lo
/// insegue, e da vicino lo attacca; se lo perde di vista cerca intorno all'ultimo punto in cui l'ha visto; se il giocatore va oltre
/// <c>senses.giveUpDistance</c>, o la ricerca non trova niente, rinuncia e torna al suo posto; chi lo colpisce, però, lo insegue anche più
/// lontano per <c>senses.grudgeSeconds</c> dal colpo. Chi si mette in allerta avvisa i vicini.
/// <para>Con le tattiche dello stadio (SNZ-223, <see cref="EnemyTactics"/>) combatte: col suo attacco carico va addosso al bersaglio, tenendosi
/// lontano dagli altri nemici, e lo attacca; mentre si ricarica gli gira attorno, verso il fianco e la schiena, e lì si ferma; ferito, o in
/// svantaggio (più giocatori che nemici attorno a sé), si tiene lontano e attacca solo chi gli arriva a tiro. Due nemici vicini girano da parti
/// opposte. Le schivate non sono qui: sono un riflesso (<see cref="DodgeReflex"/>).</para>
/// <para>Provocato (SNZ-300, <see cref="EnemySelf.TauntedBy"/>, docs/ABILITA_CLASSE.md §2.4): insegue e attacca solo chi l'ha provocato, chiunque
/// altro lo colpisca, e sa dov'è anche senza vederlo; non si ritira, non si tiene a distanza e non gira verso la schiena: mentre il suo attacco si
/// ricarica gli sta davanti, a <c>ringMetres</c>. Chi era calmo lo insegue subito, senza avvisare i vicini. Finita la provocazione gli resta il rancore
/// di sempre (<c>senses.grudgeSeconds</c>).</para>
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
        if (self.TauntedBy is { } taunter && Find(perception, taunter) is { } provoker)
        {
            return Taunted(perception, self, memory, provoker);
        }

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
        if (self.Tactics is { } tactics)
        {
            return Fight(perception, self, memory, target, distance, tactics, raisesAlarm);
        }

        return distance <= self.AttackRange
            ? new AiIntent(memory, AiPace.Stand, null, target.Position, target.Id, raisesAlarm)
            : new AiIntent(memory, AiPace.Run, target.Position, null, null, raisesAlarm);
    }

    // Combatte con le tattiche dello stadio (SNZ-223): attacca se può, se no gira attorno al bersaglio o, ferito o in svantaggio, se ne tiene lontano.
    private AiIntent Fight(AiPerception perception, EnemySelf self, AiMemory memory, SensedPlayer target, double distance, EnemyTactics tactics, bool raisesAlarm)
    {
        memory = Wound(memory, self, tactics, perception.DeltaSeconds, distance);
        var isWary = memory.RetreatSeconds > 0 || IsOutnumbered(perception, self, tactics.CrowdMetres);
        if (self.IsAttackReady && distance <= self.AttackRange)
        {
            return new AiIntent(memory with { Orbit = 0 }, AiPace.Stand, null, target.Position, target.Id, raisesAlarm);
        }

        if (self.IsAttackReady && !isWary)
        {
            return new AiIntent(memory with { Orbit = 0 }, AiPace.Run, Spaced(perception, self, target.Position, tactics.SpacingMetres), null, null, raisesAlarm);
        }

        var bearing = distance > 1e-3 ? YawOf(self.Position - target.Position) : self.Yaw + MathF.PI;
        if (isWary)
        {
            var back = Spaced(perception, self, target.Position + (Forward(bearing) * (float)tactics.RetreatMetres), tactics.SpacingMetres);
            return Toward(memory, self, back, target.Position, tactics.RingMetres, raisesAlarm);
        }

        var (orbit, isCrowded) = Orbit(perception, self, target, bearing, memory.Orbit, tactics.SpacingMetres);
        var fromFace = Math.Abs(Wrap(bearing - target.Yaw)) * 180 / Math.PI;
        var next = !isCrowded && fromFace >= tactics.FlankDegrees ? bearing : bearing + (orbit * (float)(tactics.CircleStepDegrees * Math.PI / 180));
        var around = Spaced(perception, self, target.Position + (Forward(next) * (float)tactics.RingMetres), tactics.SpacingMetres);
        return Toward(memory with { Orbit = orbit }, self, around, target.Position, tactics.RingMetres, raisesAlarm);
    }

    // Provocato (SNZ-300): solo lui, ovunque sia; il rancore resta pieno, così finita la provocazione lo insegue ancora per un po'.
    private AiIntent Taunted(AiPerception perception, EnemySelf self, AiMemory memory, SensedPlayer target)
    {
        var orbit = memory.Mode == AiMode.Chase && memory.Target == target.Id ? memory.Orbit : 0;
        memory = new AiMemory(AiMode.Chase, target.Position, target.Id, GrudgeSeconds: self.Senses.GrudgeSeconds, Orbit: orbit);
        var distance = Flat(target.Position - self.Position);
        if (self.IsAttackReady && distance <= self.AttackRange)
        {
            return new AiIntent(memory, AiPace.Stand, null, target.Position, target.Id, false);
        }

        if (self.Tactics is not { } tactics)
        {
            return new AiIntent(memory, AiPace.Run, target.Position, null, null, false);
        }

        if (self.IsAttackReady)
        {
            return new AiIntent(memory, AiPace.Run, Spaced(perception, self, target.Position, tactics.SpacingMetres), null, null, false);
        }

        // Mentre l'attacco si ricarica, davanti a lui, dove lo guarda.
        var before = Spaced(perception, self, target.Position + (Forward(target.Yaw) * (float)tactics.RingMetres), tactics.SpacingMetres);
        return Toward(memory, self, before, target.Position, tactics.RingMetres, raisesAlarm: false);
    }

    // Ferito (SNZ-239): ogni tanto, e a caso, sceglie di ritirarsi, ma per poco; raggiunto da chi lo insegue, o finito il tempo, torna ad attaccare, e
    // per un po' non sceglie di nuovo. Guarito sopra la soglia, smette.
    private static AiMemory Wound(AiMemory memory, EnemySelf self, EnemyTactics tactics, double delta, double distance)
    {
        var (retreat, pause) = (Math.Max(0, memory.RetreatSeconds - delta), Math.Max(0, memory.PauseSeconds - delta));
        var isWounded = self.HealthShare < tactics.RetreatHealthShare && tactics.RetreatChance > 0;
        if (!isWounded || distance <= self.AttackRange)
        {
            retreat = 0;
        }

        if (memory.RetreatSeconds > 0 && retreat <= 0)
        {
            pause = tactics.RetreatPauseSeconds;
        }
        else if (isWounded && memory.RetreatSeconds <= 0 && pause <= 0)
        {
            retreat = self.Chance < tactics.RetreatChance && distance > self.AttackRange ? tactics.RetreatSeconds : 0;
            pause = retreat > 0 ? 0 : tactics.RetreatPauseSeconds;
        }

        return memory with { RetreatSeconds = retreat, PauseSeconds = pause };
    }

    // Verso la meta guardando il bersaglio: correndo se è più lontana di runBeyond, se no camminando; arrivato, fermo.
    private AiIntent Toward(AiMemory memory, EnemySelf self, Vector3 to, Vector3 look, double runBeyond, bool raisesAlarm)
    {
        var way = Flat(to - self.Position);
        var pace = way <= _enemies.ArriveDistance ? AiPace.Stand : way > runBeyond ? AiPace.Run : AiPace.Walk;
        return new AiIntent(memory, pace, to, look, null, raisesAlarm);
    }

    // Da che parte gira attorno al bersaglio: via dal nemico che gli sta troppo vicino, se c'è (e allora è nella mischia); se no da dove girava, o
    // verso la schiena del bersaglio. A parità decide l'identità, così due nemici nello stesso punto vanno da parti opposte.
    private static (int Orbit, bool IsCrowded) Orbit(AiPerception perception, EnemySelf self, SensedPlayer target, float bearing, int remembered, double spacing)
    {
        if (Nearest(perception, self, spacing) is { } ally)
        {
            var offset = new Vector3(ally.Position.X - target.Position.X, 0f, ally.Position.Z - target.Position.Z);
            var side = offset.LengthSquared() > 1e-6f ? Wrap(YawOf(offset) - bearing) : 0f;
            return (side > 1e-3f ? -1 : side < -1e-3f ? 1 : self.Id.CompareTo(ally.Id) <= 0 ? 1 : -1, true);
        }

        if (remembered != 0)
        {
            return (remembered, false);
        }

        var face = Wrap(bearing - target.Yaw);
        return (face > 1e-3f ? 1 : face < -1e-3f ? -1 : self.Id.CompareTo(target.Id) <= 0 ? 1 : -1, false);
    }

    // Il nemico più vicino entro spacing metri; null se nessuno.
    private static SensedAlly? Nearest(AiPerception perception, EnemySelf self, double spacing)
    {
        SensedAlly? nearest = null;
        var best = spacing;
        for (var index = 0; index < perception.Allies.Count; index++)
        {
            var ally = perception.Allies[index];
            var distance = Flat(ally.Position - self.Position);
            if (distance < best)
            {
                (nearest, best) = (ally, distance);
            }
        }

        return nearest;
    }

    // La meta spostata via dai nemici che gli stanno a meno di spacing metri, di quanto manca; due nello stesso punto si scansano per identità.
    private static Vector3 Spaced(AiPerception perception, EnemySelf self, Vector3 goal, double spacing)
    {
        var push = Vector3.Zero;
        for (var index = 0; index < perception.Allies.Count; index++)
        {
            var ally = perception.Allies[index];
            var off = new Vector3(self.Position.X - ally.Position.X, 0f, self.Position.Z - ally.Position.Z);
            var distance = off.Length();
            if (distance >= spacing)
            {
                continue;
            }

            var away = distance > 1e-3f ? off / distance : new Vector3(self.Id.CompareTo(ally.Id) <= 0 ? 1f : -1f, 0f, 0f);
            push += away * (float)(spacing - distance);
        }

        return goal + push;
    }

    // In svantaggio: attorno a sé, entro crowd metri, più giocatori che nemici, lui compreso. 0 non conta mai.
    private static bool IsOutnumbered(AiPerception perception, EnemySelf self, double crowd)
    {
        if (crowd <= 0)
        {
            return false;
        }

        var (players, enemies) = (0, 1);
        for (var index = 0; index < perception.Players.Count; index++)
        {
            players += Flat(perception.Players[index].Position - self.Position) <= crowd ? 1 : 0;
        }

        for (var index = 0; index < perception.Allies.Count; index++)
        {
            enemies += Flat(perception.Allies[index].Position - self.Position) <= crowd ? 1 : 0;
        }

        return players > enemies;
    }

    // Verso dove punta una direzione piana, come i nodi di Godot: 0 è −Z.
    private static float YawOf(Vector3 way) => MathF.Atan2(-way.X, -way.Z);

    private static Vector3 Forward(float yaw) => new(-MathF.Sin(yaw), 0f, -MathF.Cos(yaw));

    private static float Wrap(float radians) => MathF.IEEERemainder(radians, MathF.Tau);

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
