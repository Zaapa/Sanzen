using System.Globalization;

namespace Sanzen.Core.Common.Commands;

/// <summary>
/// La lettura di una riga della console di prova (SNZ-213): quale comando della tabella, e gli argomenti controllati sui nomi che
/// ci sono (i luoghi, le specie, gli oggetti, dati da chi chiama). Le parole si separano con gli spazi; i nomi dei comandi e dei
/// contenuti non badano alle maiuscole. Nessun comando si esegue qui.
/// </summary>
public static class CommandLine
{
    /// <summary>Il tetto di una riga, in caratteri: una riga più lunga non si legge (arriva anche dalla rete).</summary>
    public const int MaxLength = 200;

    /// <summary>Il tetto di «quanti»: un limite di sicurezza dei comandi di prova, non un numero del gioco.</summary>
    public const int MaxCount = 99;

    /// <summary>Legge <paramref name="line"/> con i comandi di <paramref name="table"/>.</summary>
    public static Result<ParsedCommand> Parse(string line, IReadOnlyList<CommandSpec> table, Func<CommandArgumentKind, IReadOnlyCollection<string>> names)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(names);
        if (line.Length > MaxLength)
        {
            return Failure(CommandErrorCodes.TooLong, MaxLength.ToString(CultureInfo.InvariantCulture));
        }

        var words = Words(line);
        if (words.Length == 0)
        {
            return Failure(CommandErrorCodes.Empty, string.Empty);
        }

        if (Find(words, table) is not { } spec)
        {
            // Le prime parole di un comando più lungo («vita»): manca il resto.
            var started = table.FirstOrDefault(candidate => StartsWith(candidate.Words, words));
            return started is not null
                ? Failure(CommandErrorCodes.MissingArgument, started.Name)
                : Failure(CommandErrorCodes.UnknownCommand, words[0]);
        }

        var given = words[spec.Words.Count..];
        if (given.Length > spec.Arguments.Count)
        {
            return Failure(CommandErrorCodes.TooManyArguments, given[spec.Arguments.Count]);
        }

        var values = new List<CommandValue?>(spec.Arguments.Count);
        for (var index = 0; index < spec.Arguments.Count; index++)
        {
            var argument = spec.Arguments[index];
            if (index >= given.Length)
            {
                if (!argument.Optional)
                {
                    return Failure(CommandErrorCodes.MissingArgument, spec.Name);
                }

                values.Add(null);
                continue;
            }

            var value = Read(argument.Kind, given[index], names, out var error);
            if (value is null)
            {
                return Result<ParsedCommand>.Failure([error!]);
            }

            values.Add(value);
        }

        return Result<ParsedCommand>.Success(new ParsedCommand(spec, values));
    }

    /// <summary>Completa l'ultima parola di <paramref name="line"/>: il nome di un comando o, dopo, il nome che l'argomento vuole.</summary>
    public static CommandCompletion Complete(string line, IReadOnlyList<CommandSpec> table, Func<CommandArgumentKind, IReadOnlyCollection<string>> names)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(names);
        var words = Words(line);
        var open = line.Length == 0 || char.IsWhiteSpace(line[^1]);
        var typed = open ? string.Empty : words[^1];
        var before = open ? words : words[..^1];

        // Prima del comando intero si completa il suo nome, che può avere più parole.
        if (Find(before, table) is not { } spec)
        {
            var start = string.Join(' ', before.Append(typed)).TrimEnd();
            var commands = table.Select(candidate => candidate.Name).Where(name => Matches(name, start)).ToList();
            return Completed(line, start, commands);
        }

        var index = before.Length - spec.Words.Count;
        if (index >= spec.Arguments.Count || !IsName(spec.Arguments[index].Kind))
        {
            return new CommandCompletion(line, []);
        }

        var choices = names(spec.Arguments[index].Kind).Where(name => Matches(name, typed)).ToList();
        return Completed(line, typed, choices);
    }

    // La riga con l'ultima parola sostituita dalla parte comune delle scelte, e uno spazio se la scelta è una sola.
    private static CommandCompletion Completed(string line, string typed, List<string> choices)
    {
        choices.Sort(StringComparer.Ordinal);
        if (choices.Count == 0)
        {
            return new CommandCompletion(line, []);
        }

        var head = line.TrimEnd();
        head = head[..^typed.Length];
        if (choices.Count == 1)
        {
            return new CommandCompletion(head + choices[0] + " ", []);
        }

        var common = choices.Aggregate((first, second) => first[..CommonLength(first, second)]);
        return new CommandCompletion(head + (common.Length >= typed.Length ? common : typed), choices);
    }

    private static int CommonLength(string first, string second)
    {
        var length = 0;
        while (length < first.Length && length < second.Length && first[length] == second[length])
        {
            length++;
        }

        return length;
    }

    private static bool Matches(string name, string typed) => name.StartsWith(typed, StringComparison.OrdinalIgnoreCase);

    private static bool IsName(CommandArgumentKind kind) => kind is CommandArgumentKind.Place or CommandArgumentKind.Species or CommandArgumentKind.Item or CommandArgumentKind.Grade or CommandArgumentKind.Quest;

    private static string[] Words(string line) => line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    // Il comando più lungo le cui parole aprono la riga.
    private static CommandSpec? Find(string[] words, IReadOnlyList<CommandSpec> table) =>
        table.Where(spec => spec.Words.Count <= words.Length && StartsWith(words, spec.Words))
            .OrderByDescending(spec => spec.Words.Count)
            .FirstOrDefault();

    private static bool StartsWith(IReadOnlyList<string> words, IReadOnlyList<string> start)
    {
        if (start.Count > words.Count)
        {
            return false;
        }

        for (var index = 0; index < start.Count; index++)
        {
            if (!string.Equals(words[index], start[index], StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    private static CommandValue? Read(CommandArgumentKind kind, string word, Func<CommandArgumentKind, IReadOnlyCollection<string>> names, out Error? error)
    {
        error = null;
        switch (kind)
        {
            case CommandArgumentKind.Place:
            case CommandArgumentKind.Species:
            case CommandArgumentKind.Item:
            case CommandArgumentKind.Grade:
            case CommandArgumentKind.Quest:
                var known = names(kind).FirstOrDefault(name => string.Equals(name, word, StringComparison.OrdinalIgnoreCase));
                if (known is null)
                {
                    error = new Error(kind switch
                    {
                        CommandArgumentKind.Place => CommandErrorCodes.UnknownPlace,
                        CommandArgumentKind.Species => CommandErrorCodes.UnknownSpecies,
                        CommandArgumentKind.Grade => CommandErrorCodes.UnknownGrade,
                        CommandArgumentKind.Quest => CommandErrorCodes.UnknownQuest,
                        _ => CommandErrorCodes.UnknownItem,
                    }, word);
                    return null;
                }

                return new CommandValue(known, 0);
            case CommandArgumentKind.Count:
                return Number(word, 1, MaxCount, CommandErrorCodes.BadCount, out error);
            case CommandArgumentKind.Day:
                return Number(word, 1, GameTimeLimits.MaxDay, CommandErrorCodes.BadDay, out error);
            default:
                return Clock(word, out error);
        }
    }

    private static CommandValue? Number(string word, int least, int most, string code, out Error? error)
    {
        error = null;
        if (word.All(char.IsAsciiDigit) && int.TryParse(word, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= least && number <= most)
        {
            return new CommandValue(word, number);
        }

        error = new Error(code, word);
        return null;
    }

    // hh:mm o h:mm, da 0:00 a 23:59.
    private static CommandValue? Clock(string word, out Error? error)
    {
        error = null;
        var parts = word.Split(':');
        if (parts.Length == 2 && parts[0].Length is 1 or 2 && parts[1].Length == 2 && parts.All(part => part.All(char.IsAsciiDigit)))
        {
            var hours = int.Parse(parts[0], CultureInfo.InvariantCulture);
            var minutes = int.Parse(parts[1], CultureInfo.InvariantCulture);
            if (hours < GameTimeLimits.MinutesPerDay / 60 && minutes < 60)
            {
                return new CommandValue(word, (hours * 60) + minutes);
            }
        }

        error = new Error(CommandErrorCodes.BadClock, word);
        return null;
    }

    private static Result<ParsedCommand> Failure(string code, string detail) => Result<ParsedCommand>.Failure([new Error(code, detail)]);
}
