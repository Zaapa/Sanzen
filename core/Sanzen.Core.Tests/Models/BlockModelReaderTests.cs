using System.Text.Json.Nodes;
using Sanzen.Core.Models;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Models;

/// <summary>La lettura dei <c>.bbmodel</c> e i rifiuti della tabella di ARCHITETTURA §7.4 (T-060).</summary>
public sealed class BlockModelReaderTests
{
    public static TheoryData<string, Action<ModelSample>, string, string> Refusals => new()
    {
        { "versione sconosciuta", s => s.Root["meta"]!["format_version"] = "4.10", "meta.format_version", "4.10" },
        { "formato del modello", s => s.Root["meta"]!["model_format"] = "java_block", "meta.model_format", "java_block" },
        { "tipo non ammesso", s => Block(s)["type"] = "mesh", "blocco", "mesh" },
        { "nome ripetuto fra cubi", s => s.Cube("blocco", [0, 0, 0], [1, 1, 1], Body(s)), "blocco", "ripetuto" },
        { "nome ripetuto fra osso e cubo", s => Block(s)["name"] = "corpo", "corpo", "ripetuto" },
        { "senza nome", s => Block(s).Remove("name"), "u1", "nome" },
        { "nome che Godot cambierebbe", s => s.Elements[1]!["name"] = "socket.cima", "socket.cima", "caratter" },
        { "cubo capovolto", s => Block(s)["from"]![1] = 5, "blocco", "from" },
        { "cubo senza spessore", s => Block(s)["from"]![1] = 4, "blocco", "from" },
        { "numeri sbagliati", s => Block(s)["to"] = "grande", "blocco", "to" },
        { "inflate", s => Block(s)["inflate"] = 0.5, "blocco", "inflate" },
        { "rescale", s => Block(s)["rescale"] = true, "blocco", "rescale" },
        { "mirror_uv", s => Block(s)["mirror_uv"] = true, "blocco", "mirror_uv" },
        { "lato che manca", s => Block(s)["faces"]!.AsObject().Remove("west"), "blocco", "west" },
        { "rotazione di una faccia", s => Block(s)["faces"]!["up"]!["rotation"] = 90, "blocco", "up" },
        { "faccia con la texture non assegnata", s => Block(s)["faces"]!["up"]!.AsObject().Remove("texture"), "blocco", "up" },
        { "texture che non c'è", s => Block(s)["faces"]!["up"]!["texture"] = 7, "blocco", "7" },
        { "uv senza 4 numeri", s => Block(s)["faces"]!["up"]!["uv"] = new JsonArray(0, 0, 4), "blocco", "faccia up: uv" },
        { "misura delle UV mancante", s => { s.Texture.Remove("uv_width"); s.Root.Remove("resolution"); }, "campione.png", "uv_width" },
        { "gruppo che non è in groups", s => s.Outliner[0]!["uuid"] = "u9", "u9", "groups" },
        { "cubo fuori da un gruppo", s => s.Cube("sperso", [0, 0, 0], [1, 1, 1], null), "sperso", "gruppo" },
        { "locator fuori da un gruppo", s => s.Locator("socket_sperso", [0, 0, 0], null), "socket_sperso", "gruppo" },
        { "elemento che l'outliner non cita", s => Body(s).RemoveAt(0), "blocco", "gruppo" },
        { "relative_path con una cartella", s => s.Texture["relative_path"] = "../altro/campione.png", "campione.png", "relative_path" },
        { "relative_path con una cartella di Windows", s => s.Texture["relative_path"] = "altro\\campione.png", "campione.png", "relative_path" },
        { "relative_path assente", s => s.Texture.Remove("relative_path"), "campione.png", "relative_path" },
        { "texture che non è un PNG", s => s.Texture["relative_path"] = "campione.jpg", "campione.png", "relative_path" },
        { "nessun gruppo", s => { s.Outliner.Clear(); s.Elements.Clear(); }, "outliner", "gruppo" },
    };

    [Fact]
    public void Read_BaseModel_HasTheSkeletonCubesLocatorsAndTexture()
    {
        var model = ReadBase();

        Assert.Equal(
            [
                "pelvis<-", "torso<-pelvis", "head<-torso",
                "upper_arm_l<-torso", "forearm_l<-upper_arm_l", "hand_l<-forearm_l",
                "upper_arm_r<-torso", "forearm_r<-upper_arm_r", "hand_r<-forearm_r",
                "thigh_l<-pelvis", "shin_l<-thigh_l", "foot_l<-shin_l",
                "thigh_r<-pelvis", "shin_r<-thigh_r", "foot_r<-shin_r",
            ],
            model.Bones.Select(bone => $"{bone.Name}<-{(bone.Parent < 0 ? "" : model.Bones[bone.Parent].Name)}"));
        for (var index = 0; index < model.Bones.Count; index++)
        {
            Assert.True(model.Bones[index].Parent < index, $"{model.Bones[index].Name} viene prima di suo padre");
        }

        Assert.Equal(25, model.Cubes.Count);
        Assert.Equal(16, model.Locators.Count);
        Assert.Equal("base.png", Assert.Single(model.Textures).FileName);
        Assert.Equal("head", model.Bones[model.Locators.Single(locator => locator.Name == "socket_naso").Bone].Name);
        Assert.Equal("shin_r", model.Bones[model.Cubes.Single(cube => cube.Name == "giunto_ginocchio_r").Bone].Name);
    }

    [Fact]
    public void Read_BaseModel_SidesUseTheCommonSuffixAndTheNeckIsNotFlushWithTheChest()
    {
        var model = ReadBase();

        foreach (var name in new[] { "socket_occhio", "socket_orecchio" })
        {
            Assert.True(model.Locators.Single(locator => locator.Name == name + "_l").Position.X < 0);
            Assert.True(model.Locators.Single(locator => locator.Name == name + "_r").Position.X > 0);
        }

        var neck = model.Cubes.Single(cube => cube.Name == "collo");
        Assert.Equal((-2.5f, 1.5f), (neck.From.Z, neck.To.Z));
    }

    [Fact]
    public void Read_SourceAndAbsolutePathOfATexture_AreIgnored()
    {
        var sample = ModelSample.Valid();
        sample.Texture["source"] = "data:image/png;base64,AAAA";
        sample.Texture["path"] = "E:\\altrove\\campione.png";

        var result = BlockModelReader.Read(ModelSample.FileName, sample.ToString());

        Assert.True(result.IsSuccess);
        Assert.Equal("campione.png", Assert.Single(result.Value.Textures).FileName);
    }

    [Fact]
    public void Read_AnimationsAndUnknownFields_AreIgnoredAndAnimationsCounted()
    {
        var sample = ModelSample.Valid();
        sample.Root["animations"] = JsonNode.Parse("""[ { "name": "corsa" }, { "name": "colpo" } ]""");
        sample.Root["ai_used"] = true;

        var result = BlockModelReader.Read(ModelSample.FileName, sample.ToString());

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value.Bones);
        Assert.Equal(2, result.Value.IgnoredAnimations);
    }

    [Fact]
    public void Read_ElementsAndGroupsNotExported_StayOut()
    {
        var sample = ModelSample.Valid();
        sample.Cube("guida", [0, 0, 0], [1, 1, 1], Body(sample))["export"] = false;
        sample.Cube("appunto", [0, 0, 0], [1, 1, 1], sample.Group("bozza", parent: Body(sample)));
        sample.Root["groups"]![1]!["export"] = false;

        var result = BlockModelReader.Read(ModelSample.FileName, sample.ToString());

        Assert.True(result.IsSuccess);
        Assert.Equal("corpo", Assert.Single(result.Value.Bones).Name);
        Assert.Equal("blocco", Assert.Single(result.Value.Cubes).Name);
    }

    [Fact]
    public void Read_FaceWithoutTexture_IsNotDrawn()
    {
        var sample = ModelSample.Valid();
        Block(sample)["faces"]!["down"]!["texture"] = null;

        var result = BlockModelReader.Read(ModelSample.FileName, sample.ToString());

        Assert.True(result.IsSuccess);
        Assert.Equal(
            [CubeSide.North, CubeSide.East, CubeSide.South, CubeSide.West, CubeSide.Up],
            Assert.Single(result.Value.Cubes).Faces.Select(face => face.Side));
    }

    [Theory]
    [MemberData(nameof(Refusals), DisableDiscoveryEnumeration = true)]
    public void Read_WhatTheImporterCannotShow_IsAnErrorWithFileElementAndReason(
        string what, Action<ModelSample> spoil, string element, string reason)
    {
        var sample = ModelSample.Valid();
        spoil(sample);

        var result = BlockModelReader.Read(ModelSample.FileName, sample.ToString());

        Assert.False(result.IsSuccess, what);
        var error = Assert.IsType<ModelError>(Assert.Single(result.Errors));
        Assert.Equal(ModelSample.FileName, error.File);
        Assert.Equal(element, error.Element);
        Assert.Contains(reason, error.Reason, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{ \"meta\": ")]
    [InlineData("")]
    [InlineData("[]")]
    public void Read_BrokenJson_IsAnError(string json)
    {
        var result = BlockModelReader.Read("rotto.bbmodel", json);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("rotto.bbmodel: JSON: ", Assert.Single(result.Errors).ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"blocco\"")]
    [InlineData("\"corpo\"")]
    [InlineData("\"u0\"")]
    [InlineData("\"inflate\"")]
    public void Read_TextWithAnUnpairedSurrogate_IsAnError(string spoiled)
    {
        var sample = ModelSample.Valid();
        Block(sample)["inflate"] = 0;

        var result = BlockModelReader.Read(ModelSample.FileName, sample.ToString().Replace(spoiled, "\"\\ud800\"", StringComparison.Ordinal));

        Assert.False(result.IsSuccess);
        Assert.StartsWith("campione.bbmodel: JSON: ", Assert.Single(result.Errors).ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Read_NameWithANewLine_IsStillOneLineOfError()
    {
        var sample = ModelSample.Valid();
        Block(sample)["name"] = "bloc\r\nco";
        Block(sample)["inflate"] = 1;

        var line = Assert.Single(BlockModelReader.Read(ModelSample.FileName, sample.ToString()).Errors).ToString();

        Assert.DoesNotContain(line, char.IsControl);
        Assert.StartsWith("campione.bbmodel: bloc\\u000d\\u000aco: ", line, StringComparison.Ordinal);
    }

    [Fact]
    public void Read_MissingPng_IsAnErrorThatNamesIt()
    {
        var result = BlockModelReader.Read(ModelSample.FileName, ModelSample.Valid().ToString(), name => name != "campione.png");

        Assert.False(result.IsSuccess);
        Assert.StartsWith("campione.bbmodel: campione.png: ", Assert.Single(result.Errors).ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Read_ThreeProblems_AreAllReported()
    {
        var sample = ModelSample.Valid();
        Block(sample)["inflate"] = 1;
        sample.Cube("sperso", [0, 0, 0], [1, 1, 1], null);
        sample.Texture["relative_path"] = "texture/campione.png";

        var result = BlockModelReader.Read(ModelSample.FileName, sample.ToString());

        Assert.False(result.IsSuccess);
        Assert.Equal(["blocco", "campione.png", "sperso"], result.Errors.Cast<ModelError>().Select(error => error.Element).Order());
        Assert.All(result.Errors.Cast<ModelError>(), error => Assert.Equal(ModelSample.FileName, error.File));
        Assert.All(result.Errors.Cast<ModelError>(), error => Assert.NotEmpty(error.Reason));
    }

    internal static BlockModel ReadBase()
    {
        var result = BlockModelReader.Read("base.bbmodel", File.ReadAllText(Path.Combine(RepositoryPaths.Models, "base.bbmodel")));
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : string.Join('\n', result.Errors));
        return result.Value;
    }

    private static JsonObject Block(ModelSample sample) => sample.Elements[0]!.AsObject();

    private static JsonArray Body(ModelSample sample) => sample.Outliner[0]!["children"]!.AsArray();
}
