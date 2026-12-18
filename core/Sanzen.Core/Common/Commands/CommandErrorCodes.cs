namespace Sanzen.Core.Common.Commands;

/// <summary>
/// I codici degli errori della console di prova (SNZ-213): la UI li traduce con <c>error.&lt;codice&gt;</c>, e il dettaglio dell'errore
/// è la parola sbagliata o, per un argomento che manca, il nome del comando.
/// </summary>
public static class CommandErrorCodes
{
    public const string Empty = "console.empty";
    public const string UnknownCommand = "console.unknown_command";
    public const string MissingArgument = "console.missing_argument";
    public const string TooManyArguments = "console.too_many_arguments";
    public const string TooLong = "console.too_long";
    public const string UnknownPlace = "console.unknown_place";
    public const string UnknownSpecies = "console.unknown_species";
    public const string UnknownItem = "console.unknown_item";
    public const string UnknownGrade = "console.unknown_grade";
    public const string UnknownQuest = "console.unknown_quest";
    public const string BadCount = "console.bad_count";
    public const string BadClock = "console.bad_clock";
    public const string BadDay = "console.bad_day";
}
