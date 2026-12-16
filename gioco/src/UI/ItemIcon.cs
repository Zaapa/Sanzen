using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Models;

namespace Sanzen.UI;

/// <summary>
/// L'icona di un oggetto (SNZ-199): <c>res://asset/icone/&lt;id&gt;.png</c>, scritta da <c>strumenti/icone</c> col modello
/// dell'oggetto. La stessa nell'inventario, nell'equipaggiamento e fra le pile a terra.
/// </summary>
public static class ItemIcon
{
    /// <summary>L'icona, o <c>null</c> se l'oggetto non ne ha (la prova dei dati lo dice come errore).</summary>
    public static Texture2D? Of(ItemId item)
    {
        var path = PathOf(item);
        return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    public static string PathOf(ItemId item) => $"res://{ItemIcons.Folder}/{ItemIcons.FileName(item.Value)}";
}
