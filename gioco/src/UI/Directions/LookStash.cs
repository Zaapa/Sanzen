using System.Collections.Generic;
using Godot;

namespace Sanzen.UI.Directions;

/// <summary>
/// Ciò che una direzione ha cambiato su una schermata (SNZ-194), per rimetterlo com'era: le proprietà col loro valore di
/// prima e i nodi aggiunti. Spenta la prova, <see cref="Undo"/> riporta la schermata a quella di oggi.
/// </summary>
public sealed class LookStash
{
    private const string OverridePrefix = "theme_override_";

    private readonly List<(GodotObject Target, StringName Property, Variant Value)> _properties = [];
    private readonly List<Node> _added = [];
    private readonly HashSet<(ulong, string)> _seen = [];
    private readonly List<System.Action> _undo = [];
    private readonly List<System.Action> _undone = [];

    /// <summary>Vero se non c'è niente da rimettere.</summary>
    public bool IsEmpty => _properties.Count == 0 && _added.Count == 0 && _undo.Count == 0 && _undone.Count == 0;

    /// <summary>Cambia una proprietà, ricordando il valore di prima (solo la prima volta).</summary>
    public void Set(GodotObject target, StringName property, Variant value)
    {
        Remember(target, property);
        target.Set(property, value);
    }

    /// <summary>Ricorda il valore di una proprietà che cambierà qualcun altro, come un'animazione.</summary>
    public void Remember(GodotObject target, StringName property)
    {
        if (_seen.Add((target.GetInstanceId(), property.ToString())))
        {
            _properties.Add((target, property, target.Get(property)));
        }
    }

    /// <summary>Toglie i colori, i caratteri e le misure scritti sul nodo, così vale il tema della direzione.</summary>
    public void ClearOverrides(Control control)
    {
        foreach (var entry in control.GetPropertyList())
        {
            var name = entry["name"].AsString();
            if (name.StartsWith(OverridePrefix, System.StringComparison.Ordinal) && control.Get(name).VariantType != Variant.Type.Nil)
            {
                Set(control, name, default);
            }
        }
    }

    /// <summary>Aggiunge un nodo, che <see cref="Undo"/> toglie.</summary>
    public T Add<T>(Node parent, T node, int index = -1)
        where T : Node
    {
        parent.AddChild(node);
        if (index >= 0)
        {
            parent.MoveChild(node, index);
        }

        _added.Add(node);
        return node;
    }

    /// <summary>Qualcosa da fare per primo in <see cref="Undo"/>, come staccare un segnale.</summary>
    public void OnUndo(System.Action action) => _undo.Add(action);

    /// <summary>Qualcosa da fare per ultimo in <see cref="Undo"/>, a proprietà già rimesse.</summary>
    public void OnUndone(System.Action action) => _undone.Add(action);

    /// <summary>Un movimento della direzione: in <see cref="Undo"/> si ferma prima di rimettere le proprietà.</summary>
    public Tween Track(Tween tween)
    {
        _undo.Add(() =>
        {
            if (GodotObject.IsInstanceValid(tween))
            {
                tween.Kill();
            }
        });
        return tween;
    }

    /// <summary>Ferma i movimenti, toglie i nodi aggiunti e rimette le proprietà, dall'ultima alla prima.</summary>
    public void Undo()
    {
        foreach (var action in _undo)
        {
            action();
        }

        _undo.Clear();
        for (var i = _added.Count - 1; i >= 0; i--)
        {
            var node = _added[i];
            if (GodotObject.IsInstanceValid(node))
            {
                node.GetParent()?.RemoveChild(node);
                node.QueueFree();
            }
        }

        for (var i = _properties.Count - 1; i >= 0; i--)
        {
            var (target, property, value) = _properties[i];
            if (GodotObject.IsInstanceValid(target))
            {
                target.Set(property, value);
            }
        }

        foreach (var action in _undone)
        {
            action();
        }

        _undone.Clear();
        _added.Clear();
        _properties.Clear();
        _seen.Clear();
    }
}
