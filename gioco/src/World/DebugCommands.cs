using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using CoreError = Sanzen.Core.Common.Error;
using Sanzen.Core.Common.Commands;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Guild;
using Sanzen.Core.Sim;
using Sanzen.Net;
using Sanzen.UI;

namespace Sanzen.World;

/// <summary>
/// I comandi della console di prova (SNZ-213): la tabella, in questo posto solo, e chi li esegue. Una riga della tabella è il comando
/// (nome, testo dell'aiuto, argomenti) con la sua funzione: aggiungerne uno vuol dire una riga e una funzione. La riga la legge
/// <see cref="CommandLine"/> di Sanzen.Core, sui nomi che ci sono adesso (i <c>.livello</c> letti all'avvio, le specie e gli oggetti dei
/// dati); le regole restano di Sanzen.Core e dei gesti di sempre (<see cref="LevelTrial"/>, <see cref="MatchItems"/>, il calendario).
/// <para>Come gli altri gesti, li esegue chi decide: da soli questo PC, in gruppo l'ospite, che porta tutti e lo fa vedere a tutti. Un
/// client li chiede all'ospite (<see cref="MatchSync.RequestDebugCommand"/>), che li esegue solo se il client è entrato coi comandi di
/// prova e li ha anche lui (<see cref="DebugCommandPolicy"/>); l'esito torna a chi l'ha chiesto. «aiuto» resta su questo PC.</para>
/// </summary>
public partial class DebugCommands : Node
{
    public const string NodeName = "DebugCommands";

    /// <summary>L'aiuto, con <c>{commands}</c>: una riga per comando.</summary>
    public const string HelpKey = "debug.console.help";

    /// <summary>Come si scrive un comando nell'aiuto, con <c>{usage}</c> e <c>{help}</c>.</summary>
    public const string HelpLineKey = "debug.console.help_line";

    /// <summary>L'ospite non esegue i comandi di chi non li ha accesi, o non li ha lui.</summary>
    public const string RefusedKey = "debug.console.refused";

    /// <summary>Non c'è l'ospite a cui chiedere.</summary>
    public const string NoHostKey = "debug.console.no_host";

    /// <summary>Il comando non si può eseguire adesso, con <c>{value}</c>.</summary>
    public const string CannotKey = "debug.console.cannot";

    /// <summary>«vita piena» da KO o da morto: lì decidono la rianimazione e la rinascita.</summary>
    public const string HealDownKey = "debug.console.heal_down";

    public const string GoKey = "debug.console.done.go";
    public const string FloorKey = "debug.console.done.floor";
    public const string BossKey = "debug.console.done.boss";
    public const string EnemyKey = "debug.console.done.enemy";
    public const string BossMoveKey = "debug.console.done.boss_move";
    public const string GiveKey = "debug.console.done.give";
    public const string ClockKey = "debug.console.done.clock";
    public const string DayKey = "debug.console.done.day";
    public const string HealKey = "debug.console.done.heal";

    // SNZ-367: la bacheca della gilda, chiesta a chi decide coi messaggi veri della bacheca.
    public const string QuestAskedKey = "debug.console.done.quest_asked";
    public const string QuestBoardKey = "debug.console.done.quest_board";
    public const string QuestLineKey = "debug.console.quest.line";
    public const string QuestFreeKey = "debug.console.quest.free";
    public const string QuestActiveKey = "debug.console.quest.active";
    public const string QuestDoneKey = "debug.console.quest.done";
    public const string QuestTakenKey = "debug.console.done.quest_taken";
    public const string QuestPaidKey = "debug.console.done.quest_paid";

    // SNZ-351: l'albero della classe, finché la gilda non è in città; nel dungeon non si apre.
    public const string ClassTreeKey = "debug.console.done.class_tree";
    public const string ClassTreeDungeonKey = "debug.console.class_tree.dungeon";

    private const string Tag = "[Sanzen] console:";

    // Dove nascono i nemici del comando: a quanti metri davanti a chi l'ha chiesto, e a quanti l'uno dall'altro.
    private const float EnemiesAhead = 6f;
    private const float EnemiesApart = 1.5f;

    /// <summary>La tabella dei comandi, nell'ordine dell'aiuto: un comando, una riga.</summary>
    private static readonly Command[] Table =
    [
        new(new("vai", "debug.console.about.go", [new("debug.console.arg.place", CommandArgumentKind.Place)]), (commands, peer, line) => commands.Go(line)),
        new(new("piano", "debug.console.about.floor", [new("debug.console.arg.floor", CommandArgumentKind.Count)]), (commands, peer, line) => commands.Floor(line)),
        new(new("boss", "debug.console.about.boss", []), (commands, peer, line) => commands.Boss(line)),
        new(new("nemico", "debug.console.about.enemy", [new("debug.console.arg.species", CommandArgumentKind.Species), new("debug.console.arg.count", CommandArgumentKind.Count, Optional: true)]), (commands, peer, line) => commands.Enemy(peer, line)),
        new(new("mossa", "debug.console.about.boss_move", [new("debug.console.arg.move", CommandArgumentKind.Count)]), (commands, peer, line) => commands.BossMove(peer, line)),
        new(new("dai", "debug.console.about.give", [new("debug.console.arg.item", CommandArgumentKind.Item), new("debug.console.arg.count", CommandArgumentKind.Count, Optional: true), new("debug.console.arg.grade", CommandArgumentKind.Grade, Optional: true)]), (commands, peer, line) => commands.Give(peer, line)),
        new(new("ora", "debug.console.about.clock", [new("debug.console.arg.clock", CommandArgumentKind.Clock)]), (commands, peer, line) => commands.Clock(line)),
        new(new("giorno", "debug.console.about.day", [new("debug.console.arg.day", CommandArgumentKind.Day)]), (commands, peer, line) => commands.Day(line)),
        new(new("vita piena", "debug.console.about.heal", []), (commands, peer, line) => commands.Heal(peer)),
        new(new("bacheca", "debug.console.about.board", []), (commands, peer, line) => commands.Board(), Here: true),
        new(new("prendi", "debug.console.about.take", [new("debug.console.arg.quest", CommandArgumentKind.Quest)]), (commands, peer, line) => commands.Take(line), Here: true),
        new(new("consegna", "debug.console.about.turn_in", [new("debug.console.arg.quest", CommandArgumentKind.Quest)]), (commands, peer, line) => commands.TurnIn(line), Here: true),
        new(new("albero", "debug.console.about.class_tree", []), (commands, peer, line) => commands.ClassTree(), Here: true),
        new(new("aiuto", "debug.console.about.help", []), (commands, peer, line) => commands.Help(), Here: true),
    ];

    private static readonly CommandSpec[] Specs = [.. Table.Select(command => command.Spec)];

    private TestPlay Place => GetParent<TestPlay>();

    private MatchSync? Match => Place.GetNodeOrNull<MatchSync>("Match");

    private bool IsClient => Match is { IsClient: true };

    // SNZ-394: «mossa» chiesta senza un boss qui: vale per il primo boss che nasce con «nemico», da subito (0: nessuna).
    private int _bossMove;

    // «bacheca» chiesta: il diario che arriva si scrive nella console.
    private bool _boardAsked;

    /// <summary>I comandi, per l'aiuto e per il completamento.</summary>
    public static IReadOnlyList<CommandSpec> Commands => Specs;

    /// <summary>Se questo PC ha i comandi di prova: senza, non ne esegue e non ne chiede, e da ospite li rifiuta a tutti.</summary>
    public bool Enabled => Place.DebugCommandsEnabled;

    /// <summary>Sul client: l'esito di un comando chiesto all'ospite.</summary>
    public event Action<DebugCommandOutcome>? Answered;

    public override void _Ready()
    {
        if (Match is { } match)
        {
            match.DebugCommandAsked = Decide;
            match.DebugCommandAnswered += OnAnswered;
            if (match.Quests is { } quests)
            {
                quests.Answered += OnQuestAnswered;
                quests.JournalChanged += OnJournal;
            }
        }
    }

    public override void _ExitTree()
    {
        if (Match is { } match)
        {
            match.DebugCommandAnswered -= OnAnswered;
            if (match.Quests is { } quests)
            {
                quests.Answered -= OnQuestAnswered;
                quests.JournalChanged -= OnJournal;
            }
        }
    }

    /// <summary>I nomi che un argomento può avere adesso: i luoghi dei <c>.livello</c>, le specie e gli oggetti dei dati, i gradi (SNZ-272).</summary>
    public IReadOnlyCollection<string> Names(CommandArgumentKind kind)
    {
        var content = Place.Play?.Simulation.Content;
        return kind switch
        {
            CommandArgumentKind.Place => Place.GetNodeOrNull<LevelTrial>("LevelTrial")?.Names ?? [],
            CommandArgumentKind.Species => content is null ? [] : [.. content.Species.All.Select(species => species.Id.Value)],
            CommandArgumentKind.Item => content is null ? [] : [.. content.Items.All.Select(item => item.Id.Value)],
            CommandArgumentKind.Grade => [.. ItemGrades.All.Select(ItemGrades.Name)],
            CommandArgumentKind.Quest => content is null ? [] : [.. content.Quests.All.Select(quest => quest.Id.Value)],
            _ => [],
        };
    }

    /// <summary>Il completamento col Tab della riga che si scrive.</summary>
    public CommandCompletion Complete(string line) => CommandLine.Complete(line, Specs, Names);

    /// <summary>
    /// Una riga scritta nella console di questo PC: da soli e sull'ospite la si esegue e l'esito è il valore restituito; su un client la si
    /// chiede all'ospite, e il valore è <c>null</c>: l'esito arriva con <see cref="Answered"/>. Una riga che non si legge non parte.
    /// </summary>
    public DebugCommandOutcome? Submit(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (!Enabled)
        {
            return Failed(RefusedKey);
        }

        var parsed = CommandLine.Parse(line, Specs, Names);
        if (!parsed.IsSuccess)
        {
            return Failed(parsed.Errors[0]);
        }

        var command = Table.First(command => command.Spec == parsed.Value.Spec);
        if (command.Here || !IsClient)
        {
            return Run(Match?.OwnPeer ?? MatchSync.HostPeer, command, parsed.Value, line);
        }

        GD.Print($"{Tag} «{line}» chiesto all'ospite");
        return Match!.RequestDebugCommand(new DebugCommandRequest(line)) ? null : Failed(NoHostKey);
    }

    /// <summary>
    /// Da chi decide: una riga per il peer <paramref name="peer"/> (sé stesso, o un client), letta ed eseguita. L'esito dice com'è andata,
    /// e una riga che non si legge ha il suo errore.
    /// </summary>
    public DebugCommandOutcome Run(int peer, string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var parsed = CommandLine.Parse(line, Specs, Names);
        return parsed.IsSuccess ? Run(peer, Table.First(command => command.Spec == parsed.Value.Spec), parsed.Value, line) : Failed(parsed.Errors[0]);
    }

    /// <summary>Come si scrive un comando, con gli argomenti nella lingua di questo PC: <c>nemico ‹specie› [quanti]</c>.</summary>
    public static string Usage(CommandSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        return string.Join(' ', spec.Arguments.Select(argument =>
        {
            var label = TranslationServer.Translate(argument.Label).ToString();
            return argument.Optional ? $"[{label}]" : $"‹{label}›";
        }).Prepend(spec.Name));
    }

    // Sull'ospite: un client chiede un comando; lo esegue solo se il client e l'ospite hanno i comandi di prova.
    private void Decide(int peer, DebugCommandRequest? request)
    {
        var match = Match!;
        var seat = match.Session?.JoinedPlayers.FirstOrDefault(seat => seat.PeerId == peer);
        if (request is null || !DebugCommandPolicy.Allows(Enabled, seat))
        {
            match.LogRefusal(peer, $"{Tag} comando del peer {peer} rifiutato ({(request is null ? "illeggibile" : Enabled ? "il client non ha i comandi di prova" : "l'ospite non ha i comandi di prova")})");
            match.SendDebugOutcome(peer, Failed(RefusedKey));
            return;
        }

        match.SendDebugOutcome(peer, Run(peer, request.Line));
    }

    private void OnAnswered(DebugCommandOutcome outcome)
    {
        GD.Print($"{Tag} l'ospite risponde {outcome.Key}");
        Answered?.Invoke(outcome);
    }

    private DebugCommandOutcome Run(int peer, Command command, ParsedCommand parsed, string line)
    {
        var outcome = command.Run(this, peer, parsed);
        GD.Print($"{Tag} peer {peer}: «{line.Trim()}» → {outcome.Key}");
        return outcome;
    }

    // ---------------------------------------------------------------- i comandi

    private DebugCommandOutcome Go(ParsedCommand line)
    {
        var place = line.Text(0);
        var trial = Place.GetNodeOrNull<LevelTrial>("LevelTrial");

        // SNZ-416: una città col portale si apre vera, davanti all'altare, dove il portale porta nel dungeon; aperta da provare non ci porterebbe.
        return trial is not null && (trial.ToAltarOf(place) || trial.Go(place) is null) ? Done(GoKey, ("place", place)) : Failed(CannotKey, ("value", place));
    }

    // Il piano N del dungeon (SNZ-170): come «vai», col nome del piano; in gruppo l'ospite porta tutti.
    private DebugCommandOutcome Floor(ParsedCommand line)
    {
        var number = line.Number(0);
        var trial = Place.GetNodeOrNull<LevelTrial>("LevelTrial");
        if (trial?.Floors?.Floors is not { } floors || !floors.Has(number))
        {
            return Failed(CannotKey, ("value", line.Text(0)));
        }

        return trial.Go(floors.PlaceOf(number)) is null ? Done(FloorKey, ("floor", Number(number))) : Failed(CannotKey, ("value", line.Text(0)));
    }

    // La sala del boss dell'ultimo piano (SNZ-40), alla sua soglia: come «piano», e in gruppo l'ospite porta tutti.
    private DebugCommandOutcome Boss(ParsedCommand line)
    {
        var trial = Place.GetNodeOrNull<LevelTrial>("LevelTrial");
        if (trial?.Floors?.Floors is not { } floors || trial.GoBoss() is not null)
        {
            return Failed(CannotKey, ("value", line.Spec.Name));
        }

        return Done(BossKey, ("floor", Number(floors.Count)));
    }

    private DebugCommandOutcome Enemy(int peer, ParsedCommand line)
    {
        if (Where(peer) is not { } where)
        {
            return Failed(CannotKey, ("value", line.Spec.Name));
        }

        var species = line.Text(0);
        var before = Place.Enemies.Enemies.ToHashSet();
        var born = Place.Enemies.SpawnSpecies(new SpeciesId(species), line.Number(1, otherwise: 1), where.At, where.Yaw, EnemiesAhead, EnemiesApart);
        foreach (var enemy in Place.Enemies.Enemies)
        {
            if (_bossMove > 0 && !before.Contains(enemy) && enemy.Boss is { } fighter && fighter.Force(_bossMove - 1))
            {
                _bossMove = 0; // la mossa chiesta prima: nello stesso passo in cui nasce, prima che scelga da sé
            }
        }

        return born > 0 ? Done(EnemyKey, ("count", Number(born)), ("species", species)) : Failed(CannotKey, ("value", species));
    }

    // SNZ-394: da adesso il boss più vicino a chi l'ha chiesta fa solo la mossa col suo numero nei dati (da 1), quando vuole attaccare.
    private DebugCommandOutcome BossMove(int peer, ParsedCommand line)
    {
        var number = line.Number(0);
        var boss = Where(peer) is { } where
            ? Place.Enemies.Enemies.Where(enemy => enemy.Boss is not null && !enemy.IsDying).OrderBy(enemy => enemy.GlobalPosition.DistanceSquaredTo(where.At)).FirstOrDefault()
            : null;
        if (boss is null && number is >= 1 and <= BossDef.MostMoves)
        {
            _bossMove = number; // nessun boss qui: vale per il prossimo che nasce
            return Done(BossMoveKey, ("move", Number(number)));
        }

        if (boss?.Boss is not { } fighter || !fighter.Force(number - 1))
        {
            return Failed(CannotKey, ("value", Number(number)));
        }

        return Done(BossMoveKey, ("move", fighter.Boss.Moves[number - 1].Kind.ToString()));
    }

    private DebugCommandOutcome Give(int peer, ParsedCommand line)
    {
        var item = line.Text(0);
        if (Match?.Items is not { } items)
        {
            return Failed(CannotKey, ("value", item));
        }

        // SNZ-272: il grado, dopo quanti; senza, il Comune, come ogni oggetto nuovo.
        var grade = line.Values[2] is { } named ? ItemGrades.Parse(named.Text) ?? ItemGrade.Common : ItemGrade.Common;
        var given = items.DecideGift(peer, new ItemId(item), line.Number(1, otherwise: 1), grade);
        return given.IsSuccess ? Done(GiveKey, ("count", Number(given.Value)), ("item", item)) : Failed(given.Errors[0]);
    }

    private DebugCommandOutcome Clock(ParsedCommand line)
    {
        if (Place.Play?.Simulation.State.Calendar is not { IsDeciding: true } calendar)
        {
            return Failed(CannotKey, ("value", line.Spec.Name));
        }

        calendar.MoveTo(calendar.Day, line.Number(0));
        Match?.Clock?.TellAll(!GetTree().Paused);
        return Done(ClockKey, ("time", line.Text(0)));
    }

    private DebugCommandOutcome Day(ParsedCommand line)
    {
        if (Place.Play?.Simulation.State.Calendar is not { IsDeciding: true } calendar)
        {
            return Failed(CannotKey, ("value", line.Spec.Name));
        }

        calendar.MoveTo(line.Number(0), calendar.MinuteOfDay);
        Match?.Clock?.TellAll(!GetTree().Paused);
        return Done(DayKey, ("day", Number(calendar.Day)));
    }

    private DebugCommandOutcome Heal(int peer)
    {
        if (FighterOf(peer) is not { } fighter)
        {
            return Failed(CannotKey, ("value", "vita piena"));
        }

        if (fighter.Health.IsDead || fighter.Health.IsDown)
        {
            return Failed(HealDownKey);
        }

        fighter.Health.Restore(fighter.Health.Max);
        return Done(HealKey, ("health", Number(fighter.Health.Current)));
    }

    // SNZ-351: apre su questo PC la schermata dell'albero della classe, come il posto della gilda; nei piani del dungeon no (D-98).
    private DebugCommandOutcome ClassTree()
    {
        if (Place.Play is not { HasCharacter: true } play || Place.GetNodeOrNull<ClassTreeScreen>("ClassTreeScreen") is not { } screen)
        {
            return Failed(CannotKey, ("value", "albero"));
        }

        if (play.Simulation.State.Progression.PlaceOf(play.CharacterId) is { } at && !ClassTreeAccess.Opens(play.Simulation.Content, at.LocationId))
        {
            return Failed(ClassTreeDungeonKey);
        }

        screen.Open();
        return Done(ClassTreeKey);
    }

    // SNZ-367: la bacheca, il diario, la presa e la consegna, chiesti a chi decide coi messaggi della bacheca (MatchQuests): su un client li
    // decide l'ospite, e la risposta arriva dopo nella console.
    private DebugCommandOutcome Board()
    {
        if (Match?.Quests is not { } quests)
        {
            return Failed(CannotKey, ("value", "bacheca"));
        }

        _boardAsked = true;
        quests.RequestLook();
        return Done(QuestAskedKey, ("quest", "bacheca"));
    }

    private DebugCommandOutcome Take(ParsedCommand line)
    {
        if (Match?.Quests is not { } quests)
        {
            return Failed(CannotKey, ("value", line.Text(0)));
        }

        quests.RequestTake(new QuestId(line.Text(0)));
        return Done(QuestAskedKey, ("quest", line.Text(0)));
    }

    private DebugCommandOutcome TurnIn(ParsedCommand line)
    {
        if (Match?.Quests is not { } quests)
        {
            return Failed(CannotKey, ("value", line.Text(0)));
        }

        quests.RequestTurnIn(new QuestId(line.Text(0)));
        return Done(QuestAskedKey, ("quest", line.Text(0)));
    }

    private void OnQuestAnswered(QuestAnswer answer)
    {
        var outcome = answer.Code is { } code
            ? Failed($"error.{code}", ("value", answer.Quest))
            : answer.Act == QuestActs.TurnIn ? Done(QuestPaidKey, ("quest", answer.Quest), ("coins", Number(answer.Coins))) : Done(QuestTakenKey, ("quest", answer.Quest));
        GD.Print($"{Tag} bacheca: «{answer.Act}» {answer.Quest} → {outcome.Key}");
        Answered?.Invoke(outcome);
    }

    // Il diario chiesto con «bacheca»: un annuncio per riga, libero, preso col conto o consegnato.
    private void OnJournal(QuestJournalUpdate journal)
    {
        if (!_boardAsked || Place.Play?.Simulation.Content is not { } content)
        {
            return;
        }

        _boardAsked = false;
        var lines = journal.Board.Select(id =>
        {
            var active = journal.Active.FirstOrDefault(quest => quest.Quest == id);
            var goal = content.Quests.TryGet(new QuestId(id), out var quest) ? QuestJournals.GoalOf(quest) : 0;
            var state = active is not null ? TextTemplate(QuestActiveKey, ("count", Number(active.Count)), ("goal", Number(goal)))
                : journal.Done.Contains(id) ? TranslationServer.Translate(QuestDoneKey).ToString()
                : TranslationServer.Translate(QuestFreeKey).ToString();
            var name = TranslationServer.Translate(Sanzen.Core.Data.Localization.ContentTextKeys.NameKey(Sanzen.Core.Data.Localization.ContentTextKeys.QuestType, id)).ToString();
            return "\n" + TextTemplate(QuestLineKey, ("quest", id), ("name", name), ("state", state));
        });
        Answered?.Invoke(Done(QuestBoardKey, ("week", journal.Week.ToString(CultureInfo.InvariantCulture)), ("lines", string.Concat(lines))));
    }

    private DebugCommandOutcome Help()
    {
        var lines = Specs.Select(spec => TextTemplate(HelpLineKey, ("usage", Usage(spec)), ("help", TranslationServer.Translate(spec.HelpKey).ToString())));
        return Done(HelpKey, ("commands", string.Concat(lines.Select(line => "\n" + line))));
    }

    // ---------------------------------------------------------------- chi l'ha chiesto

    // Dove sta il personaggio del peer, e verso dove guarda: il proprio dalla camera, gli altri dalla loro pedina.
    private (Vector3 At, float Yaw)? Where(int peer)
    {
        if (Place.Play is null)
        {
            return null;
        }

        if (peer == (Match?.OwnPeer ?? MatchSync.HostPeer))
        {
            return (Place.Player.GlobalPosition, Place.Camera.LookYaw);
        }

        return Match is { } match && match.Avatars.TryGetValue(peer, out var pawn) && match.PositionOf(peer) is { } at ? (at, pawn.GlobalRotation.Y) : null;
    }

    // Il combattente del personaggio del peer.
    private Combatant? FighterOf(int peer)
    {
        if (Place.Play is not { } play)
        {
            return null;
        }

        if (peer == (Match?.OwnPeer ?? MatchSync.HostPeer))
        {
            return Place.PlayerCombat.Combatant;
        }

        return Match?.Present.FirstOrDefault(present => present.Peer == peer) is { } present && play.Simulation.State.Combat.TryGet(present.CharacterId, out var fighter)
            ? fighter
            : null;
    }

    // ---------------------------------------------------------------- gli esiti

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string TextTemplate(string key, params (string Name, string Value)[] values) =>
        Sanzen.Core.Data.Localization.TextTemplate.Fill(TranslationServer.Translate(key).ToString(), values.ToDictionary(value => value.Name, value => value.Value));

    private static DebugCommandOutcome Done(string key, params (string Name, string Value)[] values) =>
        new(true, key, values.ToDictionary(value => value.Name, value => value.Value));

    private static DebugCommandOutcome Failed(string key, params (string Name, string Value)[] values) =>
        new(false, key, values.ToDictionary(value => value.Name, value => value.Value));

    // Un errore di Sanzen.Core: la chiave è error.<codice>; un argomento che manca dice come si scrive il comando.
    private static DebugCommandOutcome Failed(CoreError error) =>
        Failed($"error.{error.Code}", ("value", error.Code == CommandErrorCodes.MissingArgument && Specs.FirstOrDefault(spec => spec.Name == error.Detail) is { } spec ? Usage(spec) : error.Detail));

    /// <summary>Un comando della tabella: com'è fatto, che cosa fa (per il peer che l'ha chiesto) e se resta su questo PC.</summary>
    private sealed record Command(CommandSpec Spec, Func<DebugCommands, int, ParsedCommand, DebugCommandOutcome> Run, bool Here = false);
}
