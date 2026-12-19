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

        return Result<ClassBook>.Success(book.With(characterClass.Id, new ClassStanding(standing.Points - wanted.Cost, [.. standing.Paid, new UnlockedNode(node, wanted.Cost)], standing.Slots)));
    }

    /// <summary><paramref name="book"/> con <paramref name="points"/> punti in più per <paramref name="characterClass"/>, e per nessun'altra.</summary>
    public static ClassBook AddPoints(ClassBook book, ClassId characterClass, int points)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentOutOfRangeException.ThrowIfNegative(points);
        var standing = book.Of(characterClass);
        var total = (int)Math.Min((long)standing.Points + points, int.MaxValue);
        return book.With(characterClass, new ClassStanding(total, standing.Paid, standing.Slots));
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

    /// <summary>
    /// Lo stato del nodo <paramref name="node"/> dell'albero di <paramref name="characterClass"/> per chi ha <paramref name="book"/> (SNZ-351): sbloccato,
    /// disponibile se <see cref="Unlock"/> passerebbe adesso, altrimenti bloccato col no che darebbe (il primo nodo richiesto che manca, o i punti).
    /// </summary>
    public static ClassNodeStatus StatusOf(ClassBook book, ClassDef characterClass, ClassNodeId node)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(characterClass);
        if (book.Of(characterClass.Id).Has(node))
        {
            return new ClassNodeStatus(ClassNodeState.Unlocked, null);
        }

        var unlocked = Unlock(book, characterClass, node);
        return unlocked.IsSuccess ? new ClassNodeStatus(ClassNodeState.Available, null) : new ClassNodeStatus(ClassNodeState.Locked, unlocked.Errors[0]);
    }

    /// <summary>
    /// Le classi sbloccate di chi ha <paramref name="book"/> (D-91, SNZ-351), nell'ordine di <paramref name="classes"/>: ogni classe base (senza
    /// <see cref="ClassDef.Parent"/>) e ogni sottoclasse che un nodo sbloccato, in un albero qualunque, sblocca (<see cref="SubclassNodeEffectDef"/>).
    /// </summary>
    public static IReadOnlyList<ClassDef> UnlockedClasses(ClassBook book, IEnumerable<ClassDef> classes)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(classes);
        var all = classes.ToList();
        var opened = new HashSet<ClassId>();
        foreach (var owner in all)
        {
            var standing = book.Of(owner.Id);
            foreach (var node in owner.Tree)
            {
                if (node.Effect is SubclassNodeEffectDef subclass && standing.Has(node.Id))
                {
                    opened.Add(subclass.Class);
                }
            }
        }

        return [.. all.Where(each => each.Parent is null || opened.Contains(each.Id))];
    }

    /// <summary>
    /// I gradini dell'albero di <paramref name="characterClass"/> (SNZ-351), per disegnarlo: nel primo i nodi che non richiedono niente, in ognuno dopo
    /// quelli il cui nodo richiesto più in basso sta nel gradino prima; dentro un gradino, nell'ordine del file. Un albero vuoto non ne ha.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<ClassNodeDef>> Tiers(ClassDef characterClass)
    {
        ArgumentNullException.ThrowIfNull(characterClass);
        var depth = new Dictionary<ClassNodeId, int>();
        int DepthOf(ClassNodeDef node, int guard)
        {
            if (depth.TryGetValue(node.Id, out var known))
            {
                return known;
            }

            // La validazione esclude i giri; il tetto è solo una cintura.
            var below = -1;
            foreach (var required in node.Requires)
            {
                if (guard < characterClass.Tree.Count && characterClass.NodeOf(required) is { } prior)
                {
                    below = Math.Max(below, DepthOf(prior, guard + 1));
                }
            }

            depth[node.Id] = below + 1;
            return below + 1;
        }

        var tiers = new List<List<ClassNodeDef>>();
        foreach (var node in characterClass.Tree)
        {
            var tier = DepthOf(node, 0);
            while (tiers.Count <= tier)
            {
                tiers.Add([]);
            }

            tiers[tier].Add(node);
        }

        return [.. tiers.Where(tier => tier.Count > 0).Select(tier => (IReadOnlyList<ClassNodeDef>)tier)];
    }

    private static Result<ClassBook> Refuse(string code, ClassNodeId node) => Result<ClassBook>.Failure([new Error(code, node.Value)]);
}
