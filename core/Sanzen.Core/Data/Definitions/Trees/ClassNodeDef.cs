using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Data.Definitions.Trees;

/// <summary>
/// Un nodo dell'albero di una classe (<c>tree</c> in <c>classi.json</c>, SNZ-345, RF-139): si sblocca coi punti di quella classe, quando i
/// nodi che richiede sono già sbloccati, e da allora fa il suo effetto, per sempre.
/// </summary>
/// <param name="Id">L'ID, unico nell'albero della classe; nei testi <c>class.&lt;classe&gt;.node.&lt;nodo&gt;.name</c> e <c>.desc</c>.</param>
/// <param name="Cost">Quanti punti della classe costa; maggiore di 0.</param>
/// <param name="Effect">Che cosa fa quando è sbloccato.</param>
public sealed record ClassNodeDef(ClassNodeId Id, int Cost, ClassNodeEffectDef Effect)
{
    /// <summary>I nodi dello stesso albero da sbloccare prima; vuoto se non ne richiede.</summary>
    public IReadOnlyList<ClassNodeId> Requires { get; init; } = [];
}
