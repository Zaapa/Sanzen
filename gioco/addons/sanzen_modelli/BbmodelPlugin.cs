#if TOOLS
using Godot;

namespace Sanzen.Addons.Modelli;

/// <summary>Il plugin dell'editor che registra l'importatore dei <c>.bbmodel</c> (ARCHITETTURA §7.4).</summary>
[Tool]
public partial class BbmodelPlugin : EditorPlugin
{
    private BbmodelImporter? _importer;

    public override void _EnterTree()
    {
        _importer = new BbmodelImporter();
        AddImportPlugin(_importer);
    }

    public override void _ExitTree()
    {
        RemoveImportPlugin(_importer);
        _importer = null;
    }
}
#endif
