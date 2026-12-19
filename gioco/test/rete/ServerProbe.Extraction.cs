using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Levels;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Interactions;
using Sanzen.World;

namespace Sanzen.Tests.Net;

/// <summary>
/// SNZ-404, il modo <c>estrazione</c> (<c>strumenti/test-server -Solo estrazione</c>): sul server dedicato un client si estrae dalla stanza di riposo
/// chiedendolo al server, e l'altro resta nel piano. <c>aldo</c> va al piano 1 con la console e <c>bruna</c> arriva col gruppo; da lontano aldo usa
/// due volte il punto d'estrazione, e il server non lo estrae; poi cammina fino al punto, lo usa, conferma, e il server porta solo lui davanti
/// all'altare della città, con ciò che ha addosso. bruna resta nel piano 1; poi va al piano 2 con la console, e aldo resta in città.
/// </summary>
public partial class ServerProbe
{
    // Quanto vicino al punto d'estrazione si ferma chi cammina, in pianta: è accanto al fuoco della stanza.
    private const float StopBeforeExtraction = 1f;

    // A che distanza, almeno, l'altro è in un altro luogo: i luoghi stanno a migliaia di metri l'uno dall'altro.
    private const float Elsewhere = 500f;

    private async Task Extraction()
    {
        var first = _role == "aldo";
        var other = _options.Require("other");
        await Enter(_options.Require("character"), true);
        if (Play?.Play is null)
        {
            return;
        }

        Step($"{_role}-dentro-estrazione");
        await WaitStep($"{other}-dentro-estrazione");
        var trial = Play.GetNode<LevelTrial>("LevelTrial");
        var floors = trial.Floors?.Floors;
        var city = trial.Floors?.Biome?.ExitTo;
        Check(floors is not null && city is not null && Play.Places?.Map.AltarOf(city) is not null, $"il dungeon c'è, con l'altare di {city}");
        if (floors is null || city is null)
        {
            return;
        }

        var (one, two) = (floors.PlaceOf(1), floors.PlaceOf(2));
        if (!first)
        {
            await Follows("aldo-piano-1-estrazione", () => trial.Level?.Plan.Level.Name == one, $"nel piano {one}, dalla console");
            await Stays(trial, one, two, city);
            return;
        }

        var asked = await Command("piano 1");
        var onOne = await WaitUntil(() => OnFloor(trial, one), PassageWaitSec);
        Check(asked is { Done: true } && onOne, $"la console porta al piano {one}: in {trial.Level?.Plan.Level.Name} a {At(Play.Player.GlobalPosition)}");
        Step("aldo-piano-1-estrazione");
        await WaitStep("bruna-piano-1-estrazione");

        // Il punto d'estrazione della stanza di riposo: un client ha l'invito, perché la rete sa chiederlo al server.
        var extract = TranslationServer.Translate(LevelTrial.ExtractKey).ToString();
        var confirm = TranslationServer.Translate(LevelTrial.ExtractConfirmKey).ToString();
        var spot = trial.Level?.GetChildren().OfType<InteractionSpot>().FirstOrDefault(each => each.Marker is { Kind: LevelMarkerKind.Point, Id: RestPoints.Extraction });
        Check(spot is not null && spot.Offered?.Invoke() != false && spot.Invitation() == extract,
            $"nel piano {one} un client ha il punto d'estrazione con l'invito «{extract}»: «{spot?.Invitation()}»");
        if (spot is null)
        {
            return;
        }

        // Da lontano: la conferma c'è, ma il server non lo estrae.
        var far = Body().DistanceTo(spot.Center);
        spot.Use();
        spot.Use();
        await Delay(3);
        Check(far > Interaction && OnFloor(trial, one) && Play.Places?.Current?.Name != city,
            string.Create(CultureInfo.InvariantCulture, $"da {far:0.0} m dal punto d'estrazione il server non lo estrae: in {trial.Level?.Plan.Level.Name}"));

        // Fino al punto, nella stanza di riposo, poi l'invito e la conferma.
        var reached = await WalkNear(trial, spot.GlobalPosition, StopBeforeExtraction);
        var near = Body().DistanceTo(spot.Center);
        Check(reached && near <= Interaction, string.Create(CultureInfo.InvariantCulture, $"cammina fino al punto d'estrazione: a {near:0.0} m, in {At(Play.Player.GlobalPosition)}"));
        // Qualcosa nello zaino, dalla console, perché il confronto non sia su uno zaino vuoto; intanto la conferma di prima scade (dungeon.rest.confirmSeconds).
        var given = await Command("dai iron_ore 2");
        var carries = await WaitUntil(() => Worn().Contains("iron_ore", System.StringComparison.Ordinal), 10);
        await Delay(4);
        var before = Worn();
        Check(given is { Done: true } && carries, $"la console mette qualcosa nello zaino: {before}");
        spot.Use();
        Check(spot.Invitation() == confirm, $"il primo uso chiede la conferma «{confirm}»: «{spot.Invitation()}»");
        spot.Use();

        var altar = Play.Places!.Map.AltarOf(city)!.Value;
        var front = Play.Places.Map.PointOf(altar.Place, altar.At);
        var portalAt = new Vector3(front.X, front.Y, front.Z);
        var atAltar = await WaitUntil(() => Play.Places.Current?.Name == city && Play.Places.Level is { Visible: true } && trial.Shown is null
            && Play.Player.GlobalPosition.DistanceTo(portalAt) < Interaction && !Play.Player.IsAirborne, PassageWaitSec);
        Check(atAltar, $"confermata l'estrazione, il server lo porta all'altare di {city}: in {Play.Places.Current?.Name} a {At(Play.Player.GlobalPosition)}, il portale in {At(portalAt)}");
        var after = Worn();
        Check(after == before, $"si esce con ciò che si aveva addosso: prima {before}, dopo {after}");
        Step("aldo-estratto");

        // bruna resta nel piano, poi va al piano 2: aldo resta in città.
        await WaitStep("bruna-piano-2-estrazione");
        await Delay(3);
        Check(Play.Places.Current?.Name == city && trial.Shown is null && Play.Player.GlobalPosition.DistanceTo(portalAt) < WithGroup,
            $"bruna va al piano {two}, e aldo resta in città: in {Play.Places.Current?.Name ?? trial.Level?.Plan.Level.Name} a {At(Play.Player.GlobalPosition)}");
        Step("aldo-fatto-estrazione");
    }

    // bruna: aldo si è estratto, e lei è ancora nel piano; poi va al piano dopo con la console, da sola.
    private async Task Stays(LevelTrial trial, string one, string two, string city)
    {
        await WaitStep("aldo-estratto");
        await Delay(2);
        var aldo = Match.Present.FirstOrDefault(present => present.Name == _options.Require("other-character"))?.Peer ?? 0;
        var apart = Match.Avatars.TryGetValue(aldo, out var pawn) ? pawn.GlobalPosition.DistanceTo(Play!.Player.GlobalPosition) : float.NaN;
        Check(OnFloor(trial, one) && Play!.Places?.Current?.Name != city && apart > Elsewhere,
            string.Create(CultureInfo.InvariantCulture, $"aldo si è estratto, e bruna resta nel piano {one}: in {trial.Level?.Plan.Level.Name} a {At(Play!.Player.GlobalPosition)}, aldo a {apart:0} m"));

        var asked = await Command("piano 2");
        var onTwo = await WaitUntil(() => OnFloor(trial, two), PassageWaitSec);
        Check(asked is { Done: true } && onTwo, $"la console porta bruna al piano {two}: in {trial.Level?.Plan.Level.Name} a {At(Play.Player.GlobalPosition)}");
        Step("bruna-piano-2-estrazione");
        await WaitStep("aldo-fatto-estrazione");
    }

    // Ciò che il personaggio di questo client ha addosso, come lo sa il client.
    private string Worn() => Play?.Play?.Carried is { } carried ? string.Join(';', CarriedItems.ToStacks(carried.Inventory).Select(stack => stack.ToString())) : "(niente)";
}
