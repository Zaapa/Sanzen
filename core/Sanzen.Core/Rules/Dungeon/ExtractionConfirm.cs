namespace Sanzen.Core.Rules.Dungeon;

/// <summary>
/// La conferma dell'estrazione (SNZ-171, DG-13): il primo uso del punto d'estrazione la chiede, e solo un secondo uso entro
/// <c>dungeon.rest.confirmSeconds</c> estrae. Passato il tempo, il primo uso dopo la chiede di nuovo. Il tempo è quello di chi la usa, in secondi.
/// </summary>
public sealed class ExtractionConfirm(double windowSeconds)
{
    private readonly double _window = windowSeconds > 0 && double.IsFinite(windowSeconds) ? windowSeconds : throw new ArgumentOutOfRangeException(nameof(windowSeconds));
    private double? _askedAt;

    /// <summary>Se la conferma è chiesta, all'istante <paramref name="now"/>: il prossimo uso estrae.</summary>
    public bool IsAsked(double now) => _askedAt is { } at && now >= at && now - at <= _window;

    /// <summary>Un uso all'istante <paramref name="now"/>: vero se conferma l'estrazione, falso se la chiede.</summary>
    public bool Use(double now)
    {
        if (IsAsked(now))
        {
            _askedAt = null;
            return true;
        }

        _askedAt = now;
        return false;
    }
}
