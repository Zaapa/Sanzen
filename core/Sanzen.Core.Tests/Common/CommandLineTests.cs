using Sanzen.Core.Common;
using Sanzen.Core.Common.Commands;

namespace Sanzen.Core.Tests.Common;

// SNZ-213: la lettura delle righe della console di prova e il completamento col Tab.
public sealed class CommandLineTests
{
    private static readonly CommandSpec Go = new("vai", "help.go", [new("luogo", CommandArgumentKind.Place)]);
    private static readonly CommandSpec Enemy = new("nemico", "help.enemy", [new("specie", CommandArgumentKind.Species), new("quanti", CommandArgumentKind.Count, Optional: true)]);
    private static readonly CommandSpec Give = new("dai", "help.give", [new("oggetto", CommandArgumentKind.Item), new("quanti", CommandArgumentKind.Count, Optional: true), new("grado", CommandArgumentKind.Grade, Optional: true)]);
    private static readonly CommandSpec Clock = new("ora", "help.clock", [new("hh:mm", CommandArgumentKind.Clock)]);
    private static readonly CommandSpec Day = new("giorno", "help.day", [new("n", CommandArgumentKind.Day)]);
    private static readonly CommandSpec Heal = new("vita piena", "help.heal", []);
    private static readonly CommandSpec Help = new("aiuto", "help.help", []);
    private static readonly CommandSpec Take = new("prendi", "help.take", [new("annuncio", CommandArgumentKind.Quest)]);
    private static readonly CommandSpec[] Table = [Go, Enemy, Give, Clock, Day, Heal, Help, Take];

    private static IReadOnlyCollection<string> Names(CommandArgumentKind kind) => kind switch
    {
        CommandArgumentKind.Place => ["rv_caverna", "rv_cripta", "casa", "dungeon_campione"],
        CommandArgumentKind.Species => ["goblin", "pit_grub"],
        CommandArgumentKind.Item => ["iron_sword", "health_potion"],
        CommandArgumentKind.Grade => ["common", "good", "fine", "masterwork"],
        CommandArgumentKind.Quest => ["hunt_pit_grub", "depth_3"],
        _ => [],
    };

    private static Result<ParsedCommand> Parse(string line) => CommandLine.Parse(line, Table, Names);

    [Fact]
    public void ACommandWithItsArgument_IsRead_WithTheNameAsTheDataKnowIt()
    {
        var read = Parse("  VAI   RV_Caverna ");

        Assert.True(read.IsSuccess);
        Assert.Same(Go, read.Value.Spec);
        Assert.Equal("rv_caverna", read.Value.Text(0));
    }

    [Fact]
    public void AnOptionalCount_CanBeLeftOut_OrWritten()
    {
        var one = Parse("nemico goblin");
        var three = Parse("dai health_potion 3");

        Assert.True(one.IsSuccess);
        Assert.Equal(1, one.Value.Number(1, otherwise: 1));
        Assert.Null(one.Value.Values[1]);
        Assert.True(three.IsSuccess);
        Assert.Equal("health_potion", three.Value.Text(0));
        Assert.Equal(3, three.Value.Number(1, otherwise: 1));
    }

    // SNZ-272: «dai» dice anche il grado, dopo quanti; senza, chi esegue dà il Comune.
    [Fact]
    public void TheGrade_CanBeWrittenAfterTheCount_OrLeftOut()
    {
        var fine = Parse("dai iron_sword 2 FINE");
        var common = Parse("dai iron_sword 2");

        Assert.True(fine.IsSuccess);
        Assert.Equal("fine", fine.Value.Text(2));
        Assert.True(common.IsSuccess);
        Assert.Null(common.Value.Values[2]);
        Assert.Equal("dai iron_sword 1 masterwork ", CommandLine.Complete("dai iron_sword 1 ma", Table, Names).Line);
    }

    // SNZ-367: «prendi» e «consegna» nominano un annuncio di quest.json; uno che i dati non hanno ha il suo errore, e il Tab lo completa.
    [Fact]
    public void AQuest_IsANameOfTheData()
    {
        var take = Parse("prendi HUNT_pit_grub");
        var unknown = Parse("prendi drago");

        Assert.True(take.IsSuccess);
        Assert.Equal("hunt_pit_grub", take.Value.Text(0));
        Assert.Equal((CommandErrorCodes.UnknownQuest, "drago"), (unknown.Errors[0].Code, unknown.Errors[0].Detail));
        Assert.Equal("prendi depth_3 ", CommandLine.Complete("prendi de", Table, Names).Line);
    }

    [Fact]
    public void ACommandOfTwoWords_AndOneWithoutArguments_AreRead()
    {
        Assert.Same(Heal, Parse("vita piena").Value.Spec);
        Assert.Same(Help, Parse("aiuto").Value.Spec);
    }

    [Theory]
    [InlineData("ora 22:30", 1350)]
    [InlineData("ora 6:05", 365)]
    [InlineData("ora 00:00", 0)]
    [InlineData("ora 23:59", 1439)]
    public void TheClock_IsTheMinuteOfTheDay(string line, int minute)
    {
        var read = Parse(line);

        Assert.True(read.IsSuccess);
        Assert.Equal(minute, read.Value.Number(0));
    }

    [Theory]
    [InlineData("", CommandErrorCodes.Empty, "")]
    [InlineData("vola via", CommandErrorCodes.UnknownCommand, "vola")]
    [InlineData("vita", CommandErrorCodes.MissingArgument, "vita piena")]
    [InlineData("vai", CommandErrorCodes.MissingArgument, "vai")]
    [InlineData("vai rv_nulla", CommandErrorCodes.UnknownPlace, "rv_nulla")]
    [InlineData("vai casa ora", CommandErrorCodes.TooManyArguments, "ora")]
    [InlineData("nemico drago", CommandErrorCodes.UnknownSpecies, "drago")]
    [InlineData("dai spada", CommandErrorCodes.UnknownItem, "spada")]
    [InlineData("dai iron_sword 0", CommandErrorCodes.BadCount, "0")]
    [InlineData("dai iron_sword 100", CommandErrorCodes.BadCount, "100")]
    [InlineData("dai iron_sword tre", CommandErrorCodes.BadCount, "tre")]
    [InlineData("dai iron_sword 1 leggendario", CommandErrorCodes.UnknownGrade, "leggendario")]
    [InlineData("ora 24:00", CommandErrorCodes.BadClock, "24:00")]
    [InlineData("ora 7", CommandErrorCodes.BadClock, "7")]
    [InlineData("ora 7:6", CommandErrorCodes.BadClock, "7:6")]
    [InlineData("giorno 0", CommandErrorCodes.BadDay, "0")]
    [InlineData("giorno 1000001", CommandErrorCodes.BadDay, "1000001")]
    public void AWrongLine_SaysWhatIsWrong_WithTheWord(string line, string code, string detail)
    {
        var read = Parse(line);

        Assert.False(read.IsSuccess);
        Assert.Equal(code, read.Errors[0].Code);
        Assert.Equal(detail, read.Errors[0].Detail);
    }

    [Fact]
    public void ALineTooLong_IsNotRead()
    {
        var read = Parse("vai " + new string('a', CommandLine.MaxLength));

        Assert.Equal(CommandErrorCodes.TooLong, read.Errors[0].Code);
    }

    [Fact]
    public void Tab_CompletesTheCommand()
    {
        Assert.Equal(new CommandCompletion("nemico ", []), CommandLine.Complete("nem", Table, Names));

        var two = CommandLine.Complete("v", Table, Names);
        Assert.Equal("v", two.Line);
        Assert.Equal(["vai", "vita piena"], two.Choices);

        Assert.Equal("vita piena ", CommandLine.Complete("vit", Table, Names).Line);
    }

    [Fact]
    public void Tab_CompletesTheNameOfThePlace_AsFarAsItIsSure()
    {
        var two = CommandLine.Complete("vai rv", Table, Names);
        Assert.Equal("vai rv_c", two.Line);
        Assert.Equal(["rv_caverna", "rv_cripta"], two.Choices);

        Assert.Equal(new CommandCompletion("vai rv_caverna ", []), CommandLine.Complete("vai rv_cav", Table, Names));
        Assert.Equal(new CommandCompletion("Vai rv_caverna ", []), CommandLine.Complete("Vai RV_CAV", Table, Names));
        Assert.Equal(4, CommandLine.Complete("vai ", Table, Names).Choices.Count);
    }

    [Fact]
    public void Tab_CompletesSpeciesAndItems_ButNotNumbers()
    {
        Assert.Equal("nemico pit_grub ", CommandLine.Complete("nemico pi", Table, Names).Line);
        Assert.Equal("dai health_potion ", CommandLine.Complete("dai he", Table, Names).Line);
        Assert.Equal(new CommandCompletion("dai iron_sword 3", []), CommandLine.Complete("dai iron_sword 3", Table, Names));
        Assert.Equal(new CommandCompletion("vai zzz", []), CommandLine.Complete("vai zzz", Table, Names));
    }
}
