using System;
using System.Collections.Generic;
using Godot;

namespace Sanzen.Net;

/// <summary>
/// I tipi di entità che l'ospite può far nascere per tutti (T-010): per ogni tipo, chi ne costruisce la
/// radice (aspetto e comportamento), uguale su ospite e client, dal testo che nasce con l'entità (che cosa c'è
/// a terra; vuoto per chi non ne ha bisogno). Il codice di rete non conosce i tipi (ARCHITETTURA §11.1, E-1):
/// li registra chi compone il gioco (gli oggetti a terra; i nemici con la loro card) e, nelle prove, la prova
/// stessa. Un tipo che sta fermo si manda solo alla nascita, non a ogni passo.
/// </summary>
public sealed class ReplicatedKinds
{
    private readonly Dictionary<string, (Func<string, Node3D?> Create, bool Still)> _kinds = new(StringComparer.Ordinal);

    public void Register(string kind, Func<Node3D> create) => _kinds[kind] = (_ => create(), false);

    /// <summary>Un tipo che si muove, costruito dal suo testo (<c>null</c> se il testo non si legge): un nemico (SNZ-21).</summary>
    public void RegisterMoving(string kind, Func<string, Node3D?> create) => _kinds[kind] = (create, false);

    /// <summary>Un tipo che sta fermo dov'è nato, costruito dal suo testo (<c>null</c> se il testo non si legge).</summary>
    public void RegisterStill(string kind, Func<string, Node3D?> create) => _kinds[kind] = (create, true);

    public bool Contains(string kind) => _kinds.ContainsKey(kind);

    public bool IsStill(string kind) => _kinds.TryGetValue(kind, out var known) && known.Still;

    /// <summary>La radice di un'entità del tipo; <c>null</c> se il tipo non è registrato o il testo non si legge.</summary>
    public Node3D? Create(string kind, string detail) => _kinds.TryGetValue(kind, out var known) ? known.Create(detail) : null;
}
