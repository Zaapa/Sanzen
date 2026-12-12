using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Save;

namespace Sanzen.Net;

/// <summary>
/// Sull'ospite, i personaggi dei membri della partita ospitata (T-011, ARCHITETTURA §6.5, §6.6): applica le
/// regole di Sanzen.Core (<see cref="MemberCharacters"/>, <see cref="CharacterCreation"/>) alla partita che
/// tiene chi compone il gioco, e la salva. Chi salva cosa e quando:
/// <list type="bullet">
/// <item>la creazione del personaggio di un membro nuovo si salva subito;</item>
/// <item>il rapporto del client (livello, esperienza, inventario, equipaggiamento) si tiene e si salva subito, così
/// un'uscita improvvisa dell'ospite non lo perde;</item>
/// <item>l'uscita (o la caduta) di un membro salva il suo personaggio dove l'ospite l'ha visto l'ultima volta,
/// o al campo base se era in un dungeon (D-42);</item>
/// <item>la chiusura della partita salva una volta, coi membri ancora dentro.</item>
/// </list>
/// Nessuna RPC: le manda <see cref="Session"/>.
/// </summary>
/// <param name="current">La partita ospitata com'è ora; <c>null</c> se non si è letta.</param>
/// <param name="commit">Tiene la partita cambiata e, col secondo argomento vero, la salva; restituisce l'esito.</param>
/// <param name="content">I registri, per la creazione e per il controllo dei rapporti.</param>
/// <param name="baseCamp">Il campo base, dove compare chi entra (oggi la scena di prova: è il segnaposto).</param>
/// <param name="lastSeen">L'ultimo punto in cui l'ospite ha visto il personaggio del peer, o <c>null</c>.</param>
public sealed class HostedCharacters(
    Func<Campaign?> current,
    Func<Campaign, bool, Result<Campaign>> commit,
    ContentDb content,
    CharacterLocation baseCamp,
    Func<int, CharacterLocation?> lastSeen) : IMemberCharacters
{
    private const string Tag = "[Sanzen] personaggi:";

    /// <summary>
    /// Se un luogo è un dungeon: chi esce lì si salva al campo base (D-42). I dungeon non ci sono ancora
    /// (T-040 e seguenti): finché la loro card non lo dà dai dati dei luoghi, nessun luogo lo è.
    /// </summary>
    public Func<string, bool> IsDungeon { get; init; } = _ => false;

    public CharacterOffer Arrive(SessionSeat seat)
    {
        ArgumentNullException.ThrowIfNull(seat);
        if (current() is not { } campaign)
        {
            return CharacterOffer.Refused(SaveErrorCodes.SaveUnreadable);
        }

        if (MemberCharacters.Of(campaign, seat.MemberId) is null)
        {
            GD.Print($"{Tag} il membro {seat.MemberId:D} non ha un personaggio in questa partita: lo crea");
            return CharacterOffer.Create;
        }

        var arrived = MemberCharacters.Arrive(campaign, seat.MemberId, baseCamp);
        commit(arrived, false);
        var character = MemberCharacters.Of(arrived, seat.MemberId)!;
        GD.Print($"{Tag} il membro {seat.MemberId:D} ritrova il personaggio {character.CharacterId:D} ({character.Name}, livello {character.Level}), al campo base");
        return CharacterOffer.Of(CharacterWire.ToNet(character));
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
        var choice = new NewCharacter(Guid.NewGuid(), member, request.Name, new RaceId(request.Race), new ClassId(request.CharacterClass), new JobId(request.Job), baseCamp);
        var created = CharacterCreation.Add(campaign, content, choice);
        if (!created.IsSuccess)
        {
            GD.Print($"{Tag} creazione del personaggio del membro {seat.MemberId:D} rifiutata: {string.Join("; ", created.Errors)}");
            return CharacterOffer.Refused(created.Errors[0].Code);
        }

        var saved = commit(created.Value, true);
        if (!saved.IsSuccess)
        {
            return CharacterOffer.Refused(saved.Errors[0].Code);
        }

        var character = MemberCharacters.Of(saved.Value, seat.MemberId)!;
        GD.Print($"{Tag} il membro {seat.MemberId:D} ha creato il personaggio {character.CharacterId:D} ({character.Name}, classe {character.CharacterClass}, job {character.Job})");
        return CharacterOffer.Of(CharacterWire.ToNet(character));
    }

    public string? Report(SessionSeat seat, CharacterReport report)
    {
        ArgumentNullException.ThrowIfNull(seat);
        ArgumentNullException.ThrowIfNull(report);
        if (current() is not { } campaign)
        {
            return SaveErrorCodes.SaveUnreadable;
        }

        var reported = CharacterWire.FromNet(report.Character, MemberCharacters.Of(campaign, seat.MemberId)?.Location ?? baseCamp);
        var updated = MemberCharacters.Report(campaign, content, seat.MemberId, reported);
        if (!updated.IsSuccess)
        {
            return string.Join("; ", updated.Errors);
        }

        var saved = commit(updated.Value, true);
        return saved.IsSuccess ? null : saved.Errors[0].Code;
    }

    public void Leave(SessionSeat seat)
    {
        ArgumentNullException.ThrowIfNull(seat);
        if (current() is not { } campaign || MemberCharacters.Of(campaign, seat.MemberId) is not { } before)
        {
            return;
        }

        var left = MemberCharacters.Leave(campaign, seat.MemberId, lastSeen(seat.PeerId), IsDungeon, baseCamp);
        var saved = commit(left, true);
        var where = MemberCharacters.Of(left, seat.MemberId)!.Location;
        GD.Print($"{Tag} il membro {seat.MemberId:D} è uscito: personaggio {before.CharacterId:D} salvato in {where.LocationId} ({where.X:0.00}, {where.Y:0.00}, {where.Z:0.00}), livello {before.Level}, esperienza {before.Experience}{(saved.IsSuccess ? string.Empty : $", NON salvato ({saved.Errors[0]})")}");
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
            campaign = MemberCharacters.Leave(campaign, seat.MemberId, lastSeen(seat.PeerId), IsDungeon, baseCamp);
        }

        var saved = commit(campaign, true);
        GD.Print($"{Tag} partita chiusa dall'ospite: {(saved.IsSuccess ? $"salvata (revisione {saved.Value.Revision})" : $"NON salvata ({saved.Errors[0]})")}, coi personaggi di {present.Count} membri ancora dentro");
    }
}
