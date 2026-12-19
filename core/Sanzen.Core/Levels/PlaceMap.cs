using System.Numerics;

namespace Sanzen.Core.Levels;

/// <summary>
/// I luoghi del gioco nell'unico mondo (SNZ-24, ARCHITETTURA §6.4, §7.5): il campo base e la città, uno ogni
/// <see cref="Spacing"/> metri lungo X. Il posto di un luogo viene dai file, uguali su ogni PC che gioca insieme (§11.5), quindi non
/// viaggia e non si salva: il salvataggio e i messaggi dicono il luogo e i metri dal suo angolo. Fuori dai luoghi, attorno
/// all'origine, c'è la scena di prova.
/// <para>Fra i luoghi si viaggia dalle uscite (<see cref="PlaceExit"/>): dal campo base si va in città, dalla città al campo base.
/// Ognuno viaggia per conto suo (D-40), e se un viaggio è vero lo dice <see cref="IsTravel"/>.</para>
/// </summary>
public sealed class PlaceMap
{
    /// <summary>Quanto distano gli angoli di due luoghi vicini: nessuno vede o tocca l'altro.</summary>
    public const float Spacing = 2000f;

    /// <summary>Quanti metri può avere camminato chi viaggia fra un messaggio e l'altro, prima di partire e appena arrivato.</summary>
    public const float Slack = 2f;

    // I luoghi da provare (SNZ-131) e i campioni non sono del gioco.
    private const string TrialFolder = "prova/";

    private readonly string _elsewhere;

    /// <param name="levels">I luoghi letti.</param>
    /// <param name="elsewhere">Il luogo di un punto che non sta in nessun luogo del gioco.</param>
    public PlaceMap(IEnumerable<Level> levels, string elsewhere)
    {
        ArgumentNullException.ThrowIfNull(levels);
        _elsewhere = elsewhere;
        var ordered = levels
            .Where(level => level.Kind is LevelKind.BaseCamp or LevelKind.Town && !level.File.StartsWith(TrialFolder, StringComparison.Ordinal))
            .OrderBy(level => level.Kind).ThenBy(level => level.Name, StringComparer.Ordinal)
            .ToList();
        All = [.. ordered.Select((level, index) => new GamePlace(level, (index + 1) * Spacing, ExitsOf(level, ordered)))];
    }

    /// <summary>I luoghi del gioco, dal primo posto.</summary>
    public IReadOnlyList<GamePlace> All { get; }

    /// <summary>Dove comincia il personaggio nuovo: il marcatore <c>inizio</c> del campo base; <c>null</c> se non c'è.</summary>
    public (string Place, Vector3 At)? Start =>
        All.FirstOrDefault(place => place.Level.Kind == LevelKind.BaseCamp) is { } camp && camp.Level.Markers.FirstOrDefault(marker => marker.Kind == LevelMarkerKind.Start) is { } start
            ? (camp.Name, new Vector3(start.X + 0.5f, start.Layer - 1f, start.Z + 0.5f))
            : null;

    /// <summary>
    /// Davanti al portale del dungeon, sull'altare della città <paramref name="town"/> (ND-01, D-86, D-87): il marcatore <c>portale</c> del suo
    /// <c>.livello</c>, coi piedi, in metri dall'angolo del luogo. Ci si arriva dall'ingresso del piano 1, dall'uscita dopo il boss e
    /// dall'estrazione, e ci si ritrova chi era in un luogo che non c'è più. <c>null</c> se il luogo non è una città o non ha il portale.
    /// </summary>
    public (string Place, Vector3 At)? AltarOf(string town) =>
        Find(town) is { Level.Kind: LevelKind.Town } place && place.Level.Markers.FirstOrDefault(marker => marker.Kind == LevelMarkerKind.Portal) is { } portal
            ? (place.Name, new Vector3(portal.X + 0.5f, portal.Layer - 1f, portal.Z + 0.5f))
            : null;

    /// <summary>Il luogo in cui sta un punto del mondo, o <c>null</c>. Non crea memoria: si chiede a ogni passo.</summary>
    public GamePlace? At(float x)
    {
        for (var index = 0; index < All.Count; index++)
        {
            if (MathF.Abs(x - All[index].CornerX - (All[index].Level.Width / 2f)) < Spacing / 2f)
            {
                return All[index];
            }
        }

        return null;
    }

    /// <summary>Il nome del luogo in cui sta un punto del mondo, come nel salvataggio.</summary>
    public string NameAt(float x) => At(x)?.Name ?? _elsewhere;

    /// <summary>Il luogo con questo nome, o <c>null</c>.</summary>
    public GamePlace? Find(string name) => All.FirstOrDefault(place => place.Name == name);

    /// <summary>Il punto del mondo che sta a <paramref name="at"/> metri dall'angolo del luogo <paramref name="place"/>.</summary>
    public Vector3 PointOf(string place, Vector3 at) => at + ((Find(place)?.CornerX ?? 0f) * Vector3.UnitX);

    /// <summary>Il punto del mondo <paramref name="point"/> come si salva: il luogo, e i metri dal suo angolo.</summary>
    public (string Place, Vector3 At) LocationOf(Vector3 point) => (NameAt(point.X), point - ((At(point.X)?.CornerX ?? 0f) * Vector3.UnitX));

    /// <summary>Se a <paramref name="at"/> metri dall'angolo di <paramref name="place"/> si è dentro un luogo del gioco che c'è ancora.</summary>
    public bool Contains(string place, Vector3 at) =>
        Find(place) is { Level: var level } && at.X >= 0f && at.X <= level.Width && at.Z >= 0f && at.Z <= level.Depth && at.Y >= -1f && at.Y <= level.Layers;

    /// <summary>Il mezzo dell'uscita, nel mondo.</summary>
    public Vector3 MiddleOf(PlaceExit exit)
    {
        ArgumentNullException.ThrowIfNull(exit);
        return exit.Middle + (Find(exit.From)!.CornerX * Vector3.UnitX);
    }

    /// <summary>Da dove si entra nel luogo in cui porta <paramref name="exit"/>: la sua uscita che riporta qui.</summary>
    public (Vector3 Point, float Yaw) ArrivalOf(PlaceExit exit)
    {
        ArgumentNullException.ThrowIfNull(exit);
        var to = Find(exit.To)!;
        var back = to.Exits.First(other => other.To == exit.From);
        return (back.Arrival + (to.CornerX * Vector3.UnitX), back.ArrivalYaw);
    }

    /// <summary>
    /// Se chi era in <paramref name="from"/> e dice di essere in <paramref name="to"/> ha viaggiato: era a <paramref name="reach"/>
    /// metri da un'uscita, ed è dove si arriva da lì. In gruppo lo chiede l'ospite, di ogni client.
    /// </summary>
    public bool IsTravel(Vector3 from, Vector3 to, float reach)
    {
        if (At(from.X) is not { } place || ReferenceEquals(place, At(to.X)))
        {
            return false;
        }

        for (var index = 0; index < place.Exits.Count; index++)
        {
            // Vicini sì, e non NaN.
            if (Vector3.Distance(MiddleOf(place.Exits[index]), from) <= reach + Slack && Vector3.Distance(ArrivalOf(place.Exits[index]).Point, to) <= Slack)
            {
                return true;
            }
        }

        return false;
    }

    // Solo le uscite scritte nel luogo (Level.Markers), e solo se il luogo in cui porta ne ha una per tornare.
    private static List<PlaceExit> ExitsOf(Level level, List<Level> all)
    {
        var other = all.FirstOrDefault(to => to.Kind == (level.Kind == LevelKind.BaseCamp ? LevelKind.Town : LevelKind.BaseCamp));
        return other is null || !other.Markers.Any(IsExit)
            ? []
            : [.. level.Markers.Where(IsExit).Select(marker => new PlaceExit(level.Name, other.Name, marker))];
    }

    private static bool IsExit(LevelMarker marker) => marker.Kind == LevelMarkerKind.Exit;
}
