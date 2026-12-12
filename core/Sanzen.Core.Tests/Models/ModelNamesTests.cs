using System.Numerics;
using Sanzen.Core.Models;

namespace Sanzen.Core.Tests.Models;

/// <summary>Ciò che l'importatore decide dal nome del file: le mipmap dell'ambiente e le texture emissive (T-065).</summary>
public sealed class ModelNamesTests
{
    [Theory]
    [InlineData("amb_pavimento.bbmodel", true)]
    [InlineData("base.bbmodel", false)]
    [InlineData("mod_amb_prova.bbmodel", false)]
    [InlineData("ambra.bbmodel", false)]
    public void IsEnvironment_IsThePrefixOfTheModel(string fileName, bool expected) =>
        Assert.Equal(expected, new BlockModel(fileName, [], [], [], [], []).IsEnvironment);

    [Theory]
    [InlineData("goblin_occhi_emissivo.png", true)]
    [InlineData("goblin.png", false)]
    [InlineData("goblin_emissivo_spento.png", false)]
    [InlineData("emissivo.png", false)]
    public void IsEmissive_IsTheSuffixOfTheTexture(string fileName, bool expected) =>
        Assert.Equal(expected, new ModelTexture(fileName, Vector2.One).IsEmissive);
}
