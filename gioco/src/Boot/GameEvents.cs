using System;
using Sanzen.Core.Events;

namespace Sanzen.Boot;

/// <summary>
/// I fatti della simulazione che la UI mostra (ARCHITETTURA §9.2: eventi C# verso la UI). Lo riempie solo
/// la sottoscrizione fatta in <see cref="GameComposition"/> (E-5); i nodi si iscrivono ai suoi eventi e se
/// ne staccano quando escono dall'albero.
/// </summary>
public sealed class GameEvents
{
    /// <summary>Un personaggio è salito di livello (T-014).</summary>
    public event Action<CharacterLeveledUp>? CharacterLeveledUp;

    internal void Raise(CharacterLeveledUp leveledUp) => CharacterLeveledUp?.Invoke(leveledUp);
}
