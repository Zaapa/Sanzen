using System;
using Sanzen.Core.Rules.Inventory;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Gameplay;

/// <summary>
/// Un compagno nello stesso luogo del personaggio di questo PC, come lo dice il mondo (T-016): chi è, dove si
/// trova e il contenitore che riceve ciò che gli si dà. Se è abbastanza vicino per ricevere un oggetto lo
/// decide <see cref="ItemRules.CanGive"/>, non chi lo descrive.
/// </summary>
/// <param name="CharacterId">Il personaggio del compagno.</param>
/// <param name="Name">Il nome che il giocatore gli ha dato (non si traduce).</param>
/// <param name="Position">Dove si trova, nel luogo.</param>
/// <param name="Inventory">Il suo inventario, che riceve gli oggetti.</param>
public sealed record Companion(Guid CharacterId, string Name, CoreVector3 Position, IItemContainer Inventory);
