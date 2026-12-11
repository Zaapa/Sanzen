namespace Sanzen.Core.Events;

/// <summary>
/// Il bus degli eventi di dominio, uno per simulazione e mai statico (ARCHITETTURA §11.3).
/// <see cref="Publish"/> è sincrono: i gestori si chiamano nell'ordine di sottoscrizione. Un evento
/// pubblicato da un gestore si mette in coda e si consegna dopo quello in corso (niente rientri, ordine
/// deterministico). Le sottoscrizioni le fa solo <c>SimulationBuilder</c> (E-5).
/// </summary>
public sealed class EventBus
{
    private readonly List<Action<IDomainEvent>> _handlers = [];
    private readonly Queue<IDomainEvent> _pending = new();
    private bool _delivering;

    public void Publish(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _pending.Enqueue(domainEvent);
        if (_delivering)
        {
            return;
        }

        _delivering = true;
        try
        {
            while (_pending.TryDequeue(out var next))
            {
                foreach (var handler in _handlers)
                {
                    handler(next);
                }
            }
        }
        finally
        {
            // Un gestore che lancia è un difetto: la coda di quel giro si scarta e il bus resta usabile.
            _pending.Clear();
            _delivering = false;
        }
    }

    internal void Subscribe<TEvent>(Action<TEvent> handler)
        where TEvent : IDomainEvent
    {
        ArgumentNullException.ThrowIfNull(handler);
        _handlers.Add(domainEvent =>
        {
            if (domainEvent is TEvent typed)
            {
                handler(typed);
            }
        });
    }
}
