#if TOOLS
using System.Collections.Generic;
using System.Linq;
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

    /// <summary>Si alza a ogni cambio della scena prodotta: le cartelle <c>.godot/</c> già piene reimportano.</summary>
    public override int _GetFormatVersion() => 1;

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
        var textures = model.Textures.Select(texture => ResourceLoader.Load<Texture2D>(directory.PathJoin(texture.FileName))).ToList();
        var unreadable = model.Textures
            .Where((_, index) => textures[index] is null)
            .Select(texture => new ModelError(model.FileName, texture.FileName, "la texture non si importa: non è un PNG leggibile"))
            .ToList();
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
