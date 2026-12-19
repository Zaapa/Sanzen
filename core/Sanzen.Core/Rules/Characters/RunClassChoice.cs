using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// La classe della run, scelta all'altare prima di entrare nel dungeon (SNZ-350, ND-08, D-91, RF-140): fra le classi sbloccate del personaggio
/// (<see cref="ClassTrees.UnlockedClasses"/>: le base e le sottoclassi sbloccate nell'albero), con quella della run di prima proposta. La run si fa
/// con quella classe, e durante la run non cambia: si sceglie solo fuori dal dungeon. Decide chi decide (l'ospite, o questo PC da soli), con
/// <see cref="WhyNot"/>. Nessuna regola guarda gli ID delle classi (E-1).
/// </summary>
public static class RunClassChoice
{
    /// <summary>Le classi fra cui il personaggio sceglie, nell'ordine dei dati.</summary>
    public static IReadOnlyList<ClassDef> Options(ClassBook book, IEnumerable<ClassDef> classes) => ClassTrees.UnlockedClasses(book, classes);

    /// <summary>
    /// La classe proposta: quella della run di prima (<paramref name="last"/>), se è fra <paramref name="options"/>; se no la prima. <c>null</c> se non ce
    /// n'è nessuna.
    /// </summary>
    public static ClassId? Proposed(IReadOnlyList<ClassDef> options, ClassId last)
    {
        ArgumentNullException.ThrowIfNull(options);
        foreach (var option in options)
        {
            if (option.Id == last)
            {
                return last;
            }
        }

        return options.Count > 0 ? options[0].Id : null;
    }

    /// <summary>
    /// Perché il personaggio non può giocare la run con <paramref name="wanted"/>, o <c>null</c> se può: una classe che i dati non hanno
    /// (<see cref="RunClassErrorCodes.UnknownClass"/>), una che non ha sbloccato (<see cref="RunClassErrorCodes.Locked"/>), o il personaggio nel dungeon
    /// (<see cref="RunClassErrorCodes.InRun"/>).
    /// </summary>
    public static string? WhyNot(ClassBook book, IEnumerable<ClassDef> classes, ClassId wanted, bool inDungeon)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(classes);
        var all = classes.ToList();
        if (all.All(each => each.Id != wanted))
        {
            return RunClassErrorCodes.UnknownClass;
        }

        if (inDungeon)
        {
            return RunClassErrorCodes.InRun;
        }

        return Options(book, all).Any(each => each.Id == wanted) ? null : RunClassErrorCodes.Locked;
    }
}
