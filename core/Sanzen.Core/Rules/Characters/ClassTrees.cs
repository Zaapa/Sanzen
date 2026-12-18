using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Trees;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Le regole dell'albero della classe (SNZ-345, D-90, RF-139). I punti di una classe si spendono solo nel suo albero: sbloccare un nodo
/// chiede che i nodi richiesti siano già sbloccati e che i punti non spesi di quella classe bastino, toglie il costo e segna il nodo;
/// altrimenti è un no col suo codice (<see cref="ClassTreeErrorCodes"/>) e niente cambia. I potenziamenti sbloccati valgono solo nelle
/// run fatte con la classe del loro albero (<see cref="AddModifiers"/>); un'abilità dei posti che un nodo sblocca si usa solo col nodo
/// sbloccato (<see cref="IsAbilityUnlocked"/>, SNZ-348). Nessuna regola guarda gli ID di classi o nodi (E-1): tutto viene
/// dai dati.
/// </summary>
public static class ClassTrees
{
    /// <summary>
    /// <paramref name="book"/> col nodo <paramref name="node"/> di <paramref name="characterClass"/> sbloccato e il suo costo tolto dai punti
    /// di quella classe; o il no, il primo che vale, in quest'ordine: il nodo che non c'è, quello già sbloccato, il primo nodo richiesto che
    /// manca («Serve prima», col suo ID nel dettaglio), i punti che non bastano.
    /// </summary>
    public static Result<ClassBook> Unlock(ClassBook book, ClassDef characterClass, ClassNodeId node)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(characterClass);
        if (characterClass.NodeOf(node) is not { } wanted)
        {
            return Refuse(ClassTreeErrorCodes.UnknownNode, node);
        }

        var standing = book.Of(characterClass.Id);
        if (standing.Has(node))
        {
            return Refuse(ClassTreeErrorCodes.AlreadyUnlocked, node);
        }

        foreach (var required in wanted.Requires)
        {
            if (!standing.Has(required))
            {
                return Refuse(ClassTreeErrorCodes.Requires, required);
            }
        }

        if (standing.Points < wanted.Cost)
        {
            return Refuse(ClassTreeErrorCodes.NotEnoughPoints, node);
        }

        return Result<ClassBook>.Success(book.With(characterClass.Id, new ClassStanding(standing.Points - wanted.Cost, [.. standing.Paid, new UnlockedNode(node, wanted.Cost)])));
    }

    /// <summary><paramref name="book"/> con <paramref name="points"/> punti in più per <paramref name="characterClass"/>, e per nessun'altra.</summary>
    public static ClassBook AddPoints(ClassBook book, ClassId characterClass, int points)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentOutOfRangeException.ThrowIfNegative(points);
        var standing = book.Of(characterClass);
        var total = (int)Math.Min((long)standing.Points + points, int.MaxValue);
        return book.With(characterClass, new ClassStanding(total, standing.Paid));
    }

    /// <summary>
    /// I potenziamenti sbloccati nell'albero di <paramref name="runClass"/>, la classe della run, e in quelli delle sue classi madri
    /// (<see cref="ClassDef.Parent"/>, D5 di SNZ-346: valgono anche nella sottoclasse), sommati in <paramref name="sums"/> per statistica e
    /// modo; quelli degli alberi delle altre classi non valgono. <paramref name="classOf"/> trova la madre fra le classi dei dati; senza, conta
    /// solo l'albero della classe della run. Si chiede a ogni passo: non alloca niente.
    /// </summary>
    public static void AddModifiers(ClassBook book, ClassDef runClass, Func<ClassId, ClassDef?>? classOf, ref ClassTreeBonus sums)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(runClass);
        var current = runClass;
        for (var step = 0; current is not null && step < ClassDef.MaxLineage; step++)
        {
            AddOwnModifiers(book, current, ref sums);
            current = current.Parent is { } parent && classOf is not null ? classOf(parent) : null;
        }
    }

    private static void AddOwnModifiers(ClassBook book, ClassDef characterClass, ref ClassTreeBonus sums)
    {
        var standing = book.Of(characterClass.Id);
        if (standing.Unlocked.Count == 0)
        {
            return;
        }

        for (var index = 0; index < characterClass.Tree.Count; index++)
        {
            if (characterClass.Tree[index] is { Effect: ModifierNodeEffectDef modifier } node && standing.Has(node.Id))
            {
                sums = sums.Plus(modifier.Stat, modifier.Kind, modifier.Value);
            }
        }
    }

    /// <summary>
    /// Se <paramref name="ability"/>, un'abilità dei posti di <paramref name="characterClass"/>, si può usare (SNZ-348, ND-05: le abilità che si
    /// sbloccavano a un livello sono nodi dell'albero): sì se nessun nodo del suo albero la sblocca, come la prima abilità della classe, o se almeno
    /// uno di quei nodi è sbloccato in <paramref name="book"/>. Si chiede a ogni passo: non alloca niente.
    /// </summary>
    public static bool IsAbilityUnlocked(ClassBook book, ClassDef characterClass, AbilityId ability)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(characterClass);
        var standing = book.Of(characterClass.Id);
        var locked = false;
        for (var index = 0; index < characterClass.Tree.Count; index++)
        {
            if (characterClass.Tree[index] is { Effect: AbilityNodeEffectDef unlocks } node && unlocks.Ability == ability)
            {
                if (standing.Has(node.Id))
                {
                    return true;
                }

                locked = true;
            }
        }

        return !locked;
    }

    /// <summary>I nodi sbloccati dell'albero di <paramref name="characterClass"/>, nell'ordine dell'albero.</summary>
    public static IReadOnlyList<ClassNodeDef> UnlockedNodes(ClassBook book, ClassDef characterClass)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(characterClass);
        var standing = book.Of(characterClass.Id);
        return [.. characterClass.Tree.Where(node => standing.Has(node.Id))];
    }

    private static Result<ClassBook> Refuse(string code, ClassNodeId node) => Result<ClassBook>.Failure([new Error(code, node.Value)]);
}
