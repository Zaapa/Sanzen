using System;
using System.Collections.Generic;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Save;

namespace Sanzen.Net;

/// <summary>
/// Sull'ospite, chi tiene i personaggi dei membri della partita ospitata (T-011): la <see cref="Session"/> gli
/// passa ciò che arriva dalla rete, per il posto (<see cref="SessionSeat"/>) da cui arriva, e manda la
/// risposta. Le regole sono di Sanzen.Core (<c>MemberCharacters</c>, <c>CharacterCreation</c>); la
/// partita e il suo salvataggio di chi compone il gioco.
/// </summary>
public interface IMemberCharacters
{
    /// <summary>Da dove comincia il personaggio del membro: l'ultimo punto in cui era, o il campo base se non ne ha ancora uno.</summary>
    CharacterLocation StartOf(Guid memberId);

    /// <summary>Il membro è entrato: il suo personaggio, col punto da cui comincia, o la richiesta di crearlo.</summary>
    CharacterOffer Arrive(SessionSeat seat);

    /// <summary>Il membro chiede di creare il suo personaggio: quello nuovo, salvato, o il motivo del no.</summary>
    CharacterOffer Create(SessionSeat seat, CharacterCreateRequest request);

    /// <summary>Il client dice com'è il suo personaggio ora; <c>null</c> se tenuto, se no il codice del rifiuto.</summary>
    string? Report(SessionSeat seat, CharacterReport report);

    /// <summary>Il personaggio del membro in questa partita, o <c>null</c> se non ce l'ha ancora.</summary>
    CampaignCharacter? CharacterOf(Guid memberId);

    /// <summary>L'inventario del membro entrato, da cambiare e poi tenere con <see cref="Store"/>; <c>null</c> se non ha ancora il personaggio.</summary>
    MemberInventory? InventoryOf(SessionSeat seat);

    /// <summary>Tiene gli inventari cambiati, tutti insieme in un salvataggio solo; <c>null</c>, o il codice se non si è salvato (in memoria restano cambiati).</summary>
    string? Store(IReadOnlyList<MemberInventory> changed);

    /// <summary>Il membro è uscito o caduto: il suo personaggio si salva come l'ha lasciato.</summary>
    void Leave(SessionSeat seat);

    /// <summary>L'ospite chiude la partita: si salva, coi personaggi dei membri ancora dentro.</summary>
    void Close(IReadOnlyList<SessionSeat> present);
}
