namespace Sanzen.Core.Data.Loading;

/// <summary>
/// Un nome d'aspetto citato da una definizione: Core lo tratta come testo, Godot lo risolve in
/// <c>res://scenes/visual/&lt;nome&gt;.tscn</c> o <c>res://scenes/vfx/&lt;nome&gt;.tscn</c>.
/// </summary>
public sealed record VisualReference(string File, string EntryId, VisualKind Kind, string Name);
