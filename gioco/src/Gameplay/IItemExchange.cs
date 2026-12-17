using System;
using System.Collections.Generic;

namespace Sanzen.Gameplay;

/// <summary>
/// Lasciare a terra, raccogliere, dare a un compagno e prendere da un corpo, come li chiede la schermata dell'inventario (RF-13, SNZ-43):
/// la stessa strada da soli, sull'ospite e sul client. Chi decide è l'ospite (da soli, questo PC): ogni
/// richiesta ha una risposta (<see cref="Answered"/>), subito o quando l'ospite l'ha mandata, e fino ad allora
/// l'oggetto resta dov'è.
/// </summary>
public interface IItemExchange
{
    /// <summary>Le pile a terra che il personaggio di questo PC può raccogliere da dove sta, in ordine di arrivo.</summary>
    IReadOnlyList<GroundPile> GroundInReach();

    /// <summary>I corpi da cui il personaggio di questo PC può prendere da dove sta, in ordine di arrivo (SNZ-43).</summary>
    IReadOnlyList<CorpseInReach> CorpsesInReach();

    /// <summary>Chiede di prendere dal corpo <paramref name="id"/> la pila <paramref name="slot"/>, o tutto con <c>null</c> (SNZ-43).</summary>
    void TakeFromCorpse(int id, int? slot);

    /// <summary>Chiede di lasciare a terra la pila del posto <paramref name="slot"/>, per intero.</summary>
    void Drop(int slot);

    /// <summary>Chiede di raccogliere la pila a terra <paramref name="id"/>.</summary>
    void PickUp(int id);

    /// <summary>
    /// Chiede di spostare la pila del posto <paramref name="slot"/> al posto <paramref name="to"/> della griglia (SNZ-198, SNZ-81), per intero o
    /// <paramref name="quantity"/> oggetti; sopra una pila dello stesso oggetto si unisce fino al massimo. Dove non entra la risposta è un no.
    /// </summary>
    void Arrange(int slot, int to, int? quantity = null);

    /// <summary>Chiede di dare la pila del posto <paramref name="slot"/> al compagno <paramref name="characterId"/>.</summary>
    void Give(int slot, Guid characterId);

    /// <summary>La risposta a una richiesta: il codice da tradurre con <c>error.&lt;codice&gt;</c>, o <c>null</c> se non c'è niente da dire.</summary>
    event Action<string?>? Answered;

    /// <summary>L'inventario del personaggio di questo PC è cambiato (anche senza una richiesta: un dono ricevuto).</summary>
    event Action? InventoryChanged;
}
