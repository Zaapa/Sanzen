using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay;

namespace Sanzen.Net;

/// <summary>
/// Sull'ospite, i personaggi dei membri della partita ospitata (T-011, ARCHITETTURA §6.5, §6.6): applica le
/// regole di Sanzen.Core (<see cref="MemberCharacters"/>, <see cref="CharacterCreation"/>) alla partita che
/// tiene chi compone il gioco, e la salva. Chi salva cosa e quando:
/// <list type="bullet">
/// <item>la creazione del personaggio di un membro nuovo si salva subito;</item>
/// <item>il rapporto del client (inventario ed equipaggiamento: il livello e l'esperienza li dà l'ospite, SNZ-92) si tiene e si salva subito, così
/// un'uscita improvvisa dell'ospite non lo perde;</item>
/// <item>l'uscita (o la caduta) di un membro salva il suo personaggio dove l'ospite l'ha visto l'ultima volta:
/// da lì ricomincia quando rientra (D-42);</item>
/// <item>la chiusura della partita salva una volta, coi membri ancora dentro.</item>
/// </list>
/// Gli oggetti che passano di mano (§6.5) li decide <see cref="MatchItems"/> sugli inventari tenuti qui
/// (<see cref="InventoryOf"/>, <see cref="Store"/>); per ogni membro entrato un <see cref="InventoryLedger"/>
/// rimette in pari i rapporti partiti prima che il client sapesse di un cambio.
/// Nessuna RPC: le manda <see cref="Session"/>.
/// </summary>
/// <param name="current">La partita ospitata com'è ora; <c>null</c> se non si è letta.</param>
/// <param name="commit">Tiene la partita cambiata e, col secondo argomento vero, la salva; restituisce l'esito.</param>
/// <param name="content">I registri, per la creazione e per il controllo dei rapporti.</param>
/// <param name="places">I luoghi del gioco: il campo base, dove comincia chi crea il personaggio, e quali sono dungeon.</param>
/// <param name="lastSeen">L'ultimo punto in cui l'ospite ha visto il personaggio del peer, o <c>null</c>.</param>
/// <param name="spill">Mette a terra accanto al personaggio del peer una pila che non gli è entrata.</param>
/// <param name="respawnAt">
/// Di un personaggio morto che aspetta di rinascere (SNZ-42), il letto in cui rinasce; <c>null</c> per chi è vivo. Finché aspetta, l'ospite
/// non tiene i suoi rapporti (gli ha già tolto tutto, e uno partito prima della morte lo riempirebbe di nuovo), e se esce si salva lì: rientra
/// già rinato.
/// </param>
public sealed class HostedCharacters(
    Func<Campaign?> current,
    Func<Campaign, bool, Result<Campaign>> commit,
    ContentDb content,
    WorldPlaces places,
    Func<int, CharacterLocation?> lastSeen,
    Action<int, ItemPile> spill,
    Func<Guid, CharacterLocation?>? respawnAt = null) : IMemberCharacters
{
    private const string Tag = "[Sanzen] personaggi:";

    // I cambi decisi dall'ospite, per i membri entrati col loro personaggio: si ricomincia da 1 a ogni ingresso.
    private readonly Dictionary<Guid, InventoryLedger> _ledgers = [];
    private readonly ItemRules _rules = new(content.Items, content.Parameters.Inventory, Guid.NewGuid);

    public CharacterLocation StartOf(Guid memberId) =>
        current() is { } campaign && MemberCharacters.Of(campaign, memberId) is { } character
            ? MemberCharacters.StartFrom(character.Location, places)
            : places.BaseCamp;

    public CharacterOffer Arrive(SessionSeat seat)
    {
        ArgumentNullException.ThrowIfNull(seat);
        if (current() is not { } campaign)
        {
            return CharacterOffer.Refused(SaveErrorCodes.SaveUnreadable);
        }

        if (MemberCharacters.Of(campaign, seat.MemberId) is null)
        {
            GD.Print($"{Tag} il membro {MemberTag.Of(seat.MemberId)} non ha un personaggio in questa partita: lo crea");
            return CharacterOffer.Create;
        }

        var arrived = MemberCharacters.Arrive(campaign, seat.MemberId, places);
        commit(arrived, false);
        var character = MemberCharacters.Of(arrived, seat.MemberId)!;
        GD.Print($"{Tag} il membro {MemberTag.Of(seat.MemberId)} ritrova il personaggio {character.CharacterId:D} ({character.Name}, livello {character.Level}), in {Describe(character.Location)}");
        _ledgers[seat.MemberId] = new InventoryLedger(_rules);
        return Offer(character);
    }

    public CharacterOffer Create(SessionSeat seat, CharacterCreateRequest request)
    {
        ArgumentNullException.ThrowIfNull(seat);
        ArgumentNullException.ThrowIfNull(request);
        if (current() is not { } campaign)
        {
            return CharacterOffer.Refused(SaveErrorCodes.SaveUnreadable);
        }

        var member = new CampaignMember(seat.MemberId, seat.DisplayName ?? NameText.Clean(request.Name));
        var choice = new NewCharacter(Guid.NewGuid(), member, request.Name, new RaceId(request.Race), new ClassId(request.CharacterClass), new JobId(request.Job), places.BaseCamp, request.Appearance);
        var created = CharacterCreation.Add(campaign, content, choice);
        if (!created.IsSuccess)
        {
            GD.Print($"{Tag} creazione del personaggio del membro {MemberTag.Of(seat.MemberId)} rifiutata: {string.Join("; ", created.Errors)}");
            return CharacterOffer.Refused(created.Errors[0].Code);
        }

        var saved = commit(created.Value, true);
        if (!saved.IsSuccess)
        {
            return CharacterOffer.Refused(saved.Errors[0].Code);
        }

        var character = MemberCharacters.Of(saved.Value, seat.MemberId)!;
        GD.Print($"{Tag} il membro {MemberTag.Of(seat.MemberId)} ha creato il personaggio {character.CharacterId:D} ({character.Name}, classe {character.CharacterClass}, job {character.Job})");
        _ledgers[seat.MemberId] = new InventoryLedger(_rules);
        return Offer(character);
    }

    public string? Report(SessionSeat seat, CharacterReport report)
    {
        ArgumentNullException.ThrowIfNull(seat);
        ArgumentNullException.ThrowIfNull(report);
        if (current() is not { } campaign)
        {
            return SaveErrorCodes.SaveUnreadable;
        }

        if (!_ledgers.TryGetValue(seat.MemberId, out var ledger))
        {
            return SaveErrorCodes.CharacterNotYours;
        }

        // SNZ-198: ogni pila dentro la griglia e nessuna sopra un'altra, se no il rapporto non si tiene.
        var parameters = content.Parameters.Inventory;
        var placed = report.Character.Inventory.Select(CharacterWire.ToPlaced).ToList();
        if (placed.Any(entry => entry is null || !content.Items.TryGet(entry.Pile.ItemId, out _))
            || CharacterInventory.Read(parameters.Width, parameters.Height, SizeOf, placed) is not { } reportedInventory)
        {
            return SaveErrorCodes.SaveUnreadable;
        }

        // SNZ-209: un posto che non esiste, o due pezzi nello stesso, e il rapporto non si tiene; il posto giusto lo controlla MemberCharacters.
        if (CharacterWire.UnknownSlots(report.Character))
        {
            return SaveErrorCodes.EquipmentRefused;
        }

        // SNZ-272: una pila di un grado che non c'è, e il rapporto non si tiene.
        if (CharacterWire.UnknownGrades(report.Character))
        {
            return SaveErrorCodes.SaveUnreadable;
        }

        if (respawnAt?.Invoke(report.Character.CharacterId) is not null)
        {
            return null; // morto: l'ospite gli ha già tolto tutto, e ciò che riceve lo tiene lui (SNZ-42)
        }

        // Il rapporto può essere partito prima che il client sapesse di ciò che l'ospite gli ha tolto o dato.
        var reported = CharacterWire.FromNet(report.Character, MemberCharacters.Of(campaign, seat.MemberId)?.Location ?? places.BaseCamp);
        var reading = ledger.Read(
            reportedInventory,
            report.Applied,
            [.. report.Spilled.Select(fallen => new InventorySpill(fallen.Number, fallen.Quantity))]);
        if (!reading.IsSuccess)
        {
            return string.Join("; ", reading.Errors);
        }

        reported = reported with { Inventory = CarriedItems.ToStacks(reading.Value.Inventory) };
        var updated = MemberCharacters.Report(campaign, content, seat.MemberId, reported);
        if (!updated.IsSuccess)
        {
            return string.Join("; ", updated.Errors);
        }

        ledger.Accept(reading.Value);
        var saved = commit(updated.Value, true);
        foreach (var pile in reading.Value.Spilled)
        {
            spill(seat.PeerId, pile);
        }

        return saved.IsSuccess ? null : saved.Errors[0].Code;
    }

    public CampaignCharacter? CharacterOf(Guid memberId) => current() is { } campaign ? MemberCharacters.Of(campaign, memberId) : null;

    public MemberInventory? InventoryOf(SessionSeat seat)
    {
        ArgumentNullException.ThrowIfNull(seat);
        return _ledgers.TryGetValue(seat.MemberId, out var ledger) && CharacterOf(seat.MemberId) is { } character
            ? new MemberInventory(seat, CarriedItems.InventoryOf(character, content), ledger)
            : null;
    }

    public string? Store(IReadOnlyList<MemberInventory> changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        if (current() is not { } campaign)
        {
            return SaveErrorCodes.SaveUnreadable;
        }

        foreach (var member in changed)
        {
            campaign = MemberCharacters.Carry(campaign, member.Seat.MemberId, CarriedItems.ToStacks(member.Inventory));
        }

        var saved = commit(campaign, true);
        return saved.IsSuccess ? null : saved.Errors[0].Code;
    }

    public void Leave(SessionSeat seat)
    {
        ArgumentNullException.ThrowIfNull(seat);
        if (current() is not { } campaign || MemberCharacters.Of(campaign, seat.MemberId) is not { } before)
        {
            return;
        }

        // Ciò che non gli sarebbe entrato non ha fatto in tempo a dirlo: a terra, dov'era.
        if (_ledgers.Remove(seat.MemberId, out var ledger))
        {
            foreach (var pile in ledger.Unplaced)
            {
                spill(seat.PeerId, pile);
            }
        }

        var left = MemberCharacters.Leave(campaign, seat.MemberId, respawnAt?.Invoke(before.CharacterId) ?? lastSeen(seat.PeerId));
        var saved = commit(left, true);
        var where = MemberCharacters.Of(left, seat.MemberId)!.Location;
        GD.Print($"{Tag} il membro {MemberTag.Of(seat.MemberId)} è uscito: personaggio {before.CharacterId:D} salvato in {Describe(where)}, livello {before.Level}, esperienza {before.Experience}{(saved.IsSuccess ? string.Empty : $", NON salvato ({saved.Errors[0]})")}");
    }

    public void Close(IReadOnlyList<SessionSeat> present)
    {
        ArgumentNullException.ThrowIfNull(present);
        if (current() is not { } campaign)
        {
            return;
        }

        foreach (var seat in present)
        {
            var bed = MemberCharacters.Of(campaign, seat.MemberId) is { } character ? respawnAt?.Invoke(character.CharacterId) : null;
            campaign = MemberCharacters.Leave(campaign, seat.MemberId, bed ?? lastSeen(seat.PeerId));
        }

        var saved = commit(campaign, true);
        GD.Print($"{Tag} partita chiusa dall'ospite: {(saved.IsSuccess ? $"salvata (revisione {saved.Value.Revision})" : $"NON salvata ({saved.Errors[0]})")}, coi personaggi di {present.Count} membri ancora dentro");
    }

    private CellSize SizeOf(ItemId itemId) => content.Items.Get(itemId).Size;

    private CharacterOffer Offer(CampaignCharacter character) => CharacterOffer.Of(
        CharacterWire.ToNet(character),
        CharacterWire.ToNet(character.Location),
        MemberCharacters.ProtectionSeconds(character.Location, places, content.Parameters.Dungeon));

    private static string Describe(CharacterLocation at) => $"{at.LocationId} ({at.X:0.00}, {at.Y:0.00}, {at.Z:0.00})";
}
