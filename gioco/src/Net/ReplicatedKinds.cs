using System;
using System.Collections.Generic;
using Godot;

namespace Sanzen.Net;

/// <summary>
/// I tipi di entità che l'ospite può far nascere per tutti (T-010): per ogni tipo, chi ne costruisce la
/// radice (aspetto e comportamento), uguale su ospite e client. Il codice di rete non conosce i tipi
/// (ARCHITETTURA §11.1, E-1): li registra chi compone il gioco (i nemici e gli oggetti a terra con le loro
/// card; nella MVP di oggi nessuno) e, nelle prove, la prova stessa.
/// </summary>
public sealed class ReplicatedKinds
{
    private readonly Dictionary<string, Func<Node3D>> _factories = new(StringComparer.Ordinal);

    public void Register(string kind, Func<Node3D> create) => _factories[kind] = create;

    public bool Contains(string kind) => _factories.ContainsKey(kind);

    /// <summary>La radice di un'entità del tipo; <c>null</c> se il tipo non è registrato.</summary>
    public Node3D? Create(string kind) => _factories.TryGetValue(kind, out var create) ? create() : null;
}
