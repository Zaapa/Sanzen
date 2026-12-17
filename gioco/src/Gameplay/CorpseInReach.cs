using System.Collections.Generic;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Gameplay;

/// <summary>
/// Un corpo da cui il personaggio di questo PC può prendere da dove sta (SNZ-43): il numero della sua entità, che cambia a ogni presa, il
/// nome del morto, se è un nemico (il suo titolo non tratta la specie come un nome proprio) e ciò che porta, nell'ordine in cui lo porta.
/// </summary>
public sealed record CorpseInReach(int Id, string Name, IReadOnlyList<ItemPile> Items, bool IsEnemy = false);
