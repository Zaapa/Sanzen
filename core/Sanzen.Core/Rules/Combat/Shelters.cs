using System.Numerics;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// I ripari (SNZ-171, DG-13): le stanze di riposo dei piani aperti, ognuna come le celle del suo pavimento in un luogo. Chi sta in un riparo non
/// colpisce e non è colpito (<see cref="Combatant.IsSheltered"/>, <see cref="Damage.CanHurt"/>), e i nemici non ci entrano: si fermano alla soglia
/// (<see cref="Blocks"/>). Le celle sono di un metro, dall'angolo <c>(originX, originZ)</c> del luogo nel mondo, come le posizioni di chi combatte.
/// Le apre il gioco quando un piano si costruisce, su ogni PC; non si salvano, perché il piano rinasce uguale dal seme.
/// </summary>
public sealed class Shelters
{
    private readonly Dictionary<string, Zone> _zones = new(StringComparer.Ordinal);

    /// <summary>I luoghi che hanno un riparo aperto.</summary>
    public IReadOnlyCollection<string> Locations => _zones.Keys;

    /// <summary>Il riparo del luogo <paramref name="location"/>: le celle <paramref name="cells"/> dall'angolo. Prende il posto di quello di prima.</summary>
    public void Open(string location, double originX, double originZ, IEnumerable<(int X, int Z)> cells)
    {
        ArgumentException.ThrowIfNullOrEmpty(location);
        ArgumentNullException.ThrowIfNull(cells);
        _zones[location] = new Zone(originX, originZ, [.. cells]);
    }

    /// <summary>Il luogo non ha più il riparo.</summary>
    public void Close(string location)
    {
        ArgumentNullException.ThrowIfNull(location);
        _zones.Remove(location);
    }

    /// <summary>Se il punto <paramref name="position"/> del luogo <paramref name="location"/> sta nel suo riparo.</summary>
    public bool Contains(string location, Vector3 position)
    {
        ArgumentNullException.ThrowIfNull(location);
        return _zones.TryGetValue(location, out var zone) && zone.Contains(position);
    }

    /// <summary>
    /// Se il passo da <paramref name="from"/> a <paramref name="to"/>, nel luogo <paramref name="location"/>, entra nel riparo da fuori: un nemico non lo
    /// fa, e resta alla soglia. Chi è già dentro può uscire.
    /// </summary>
    public bool Blocks(string location, Vector3 from, Vector3 to) => !Contains(location, from) && Contains(location, to);

    private sealed record Zone(double OriginX, double OriginZ, HashSet<(int X, int Z)> Cells)
    {
        public bool Contains(Vector3 position) =>
            Cells.Contains(((int)Math.Floor(position.X - OriginX), (int)Math.Floor(position.Z - OriginZ)));
    }
}
