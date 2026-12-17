using System;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Gameplay;

/// <summary>
/// Costruire una struttura su un lotto del campo base, come lo chiede la schermata della costruzione (SNZ-26): la stessa strada degli altri
/// scambi di oggetti (<see cref="IRecipeWork"/>). Decide l'ospite (da soli, questo PC), con <c>Rules/Building</c> sull'inventario del
/// personaggio: ogni richiesta ha la sua risposta (<see cref="Answered"/>), e fino ad allora l'inventario non cambia.
/// </summary>
public interface IStructureBuild
{
    /// <summary>La risposta a una costruzione riuscita: la struttura è sul lotto e il costo è tolto. Solo questa è una riuscita.</summary>
    const string Built = "building_done";

    /// <summary>Il rifiuto di chi decide quando non può costruire per quel personaggio: non c'è il campo, il personaggio o il suo inventario.</summary>
    const string Unavailable = "building_unavailable";

    /// <summary>Chiede di costruire <paramref name="structure"/> sul lotto <paramref name="plotId"/>, pagando con l'inventario.</summary>
    void Build(string plotId, StructureId structure);

    /// <summary>La risposta: <see cref="Built"/> se è andata, se no il codice del rifiuto da tradurre con <c>error.&lt;codice&gt;</c>.</summary>
    event Action<string?>? Answered;

    /// <summary>L'inventario del personaggio di questo PC è cambiato.</summary>
    event Action? InventoryChanged;
}
