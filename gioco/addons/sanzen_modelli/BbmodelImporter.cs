#if TOOLS
using System.Collections.Generic;
using Godot;
using Godot.Collections;
using Sanzen.Core.Models;

namespace Sanzen.Addons.Modelli;

/// <summary>
/// Importa un <c>.bbmodel</c> come <see cref="PackedScene"/> (ARCHITETTURA §7.4): legge il file, chiama
/// <see cref="BlockModelReader"/> e fa costruire la scena a <see cref="ModelSceneBuilder"/>. Ogni problema
/// è una riga d'errore <c>[modelli] file: elemento: motivo</c>; il file sbagliato non si importa, gli altri sì.
/// </summary>
[Tool]
public partial class BbmodelImporter : EditorImportPlugin
{
    // Dopo le texture (ordine 0), che la scena cita come risorse già importate.
    private const int AfterTextures = 100;

    public override string _GetImporterName() => "sanzen.bbmodel";

    public override string _GetVisibleName() => "Modello Blockbench";

    public override string[] _GetRecognizedExtensions() => ["bbmodel"];

    public override string _GetSaveExtension() => "scn";

    public override string _GetResourceType() => "PackedScene";

    public override float _GetPriority() => 1;

    public override int _GetImportOrder() => AfterTextures;

    /// <summary>
    /// Si alza a ogni cambio della scena prodotta. Col numero nuovo si consegnano anche i <c>.bbmodel.import</c>
    /// rifatti da <c>strumenti/import</c>: è il loro cambio che fa reimportare le cartelle <c>.godot/</c> già
    /// piene, perché il motore non confronta la versione finché i file non cambiano.
    /// </summary>
    public override int _GetFormatVersion() => 2;

    public override bool _CanImportThreaded() => false;

    public override int _GetPresetCount() => 0;

    public override Array<Dictionary> _GetImportOptions(string path, int presetIndex) => [];

    public override bool _GetOptionVisibility(string path, StringName optionName, Dictionary options) => true;

    public override Error _Import(
        string sourceFile, string savePath, Dictionary options, Array<string> platformVariants, Array<string> genFiles)
    {
        var directory = sourceFile.GetBaseDir();
        var read = BlockModelReader.Read(
            sourceFile.GetFile(),
            FileAccess.GetFileAsString(sourceFile),
            texture => FileAccess.FileExists(directory.PathJoin(texture)));
        if (!read.IsSuccess)
        {
            return Refuse(read.Errors);
        }

        var model = read.Value;
        var textures = new List<Texture2D>();
        var unreadable = new List<ModelError>();
        foreach (var texture in model.Textures)
        {
            if (LoadTexture(directory.PathJoin(texture.FileName)) is { } loaded)
            {
                textures.Add(loaded);
            }
            else
            {
                unreadable.Add(new ModelError(model.FileName, texture.FileName, "la texture non si importa: non è un PNG leggibile"));
            }
        }

        if (unreadable.Count > 0)
        {
            return Refuse(unreadable);
        }

        if (model.IgnoredAnimations > 0)
        {
            GD.Print($"[modelli] {model.FileName}: {model.IgnoredAnimations} animazioni ignorate (T-064)");
        }

        var root = ModelSceneBuilder.Build(model, textures);
        var scene = new PackedScene();
        var result = scene.Pack(root);
        root.Free();
        return result == Error.Ok ? ResourceSaver.Save(scene, $"{savePath}.{_GetSaveExtension()}") : result;
    }

    // L'ordine d'importazione non basta quando si riprova un modello a cui mancava il PNG: il motore può
    // arrivare qui prima di averlo importato, e allora glielo si chiede.
    private Texture2D? LoadTexture(string path)
    {
        if (!ResourceLoader.Exists(path))
        {
            AppendImportExternalResource(path);
        }

        return ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
    }

    private static Error Refuse(IEnumerable<Sanzen.Core.Common.Error> errors)
    {
        foreach (var error in errors)
        {
            GD.PushError($"[modelli] {error}");
        }

        return Error.InvalidData;
    }
}
#endif
