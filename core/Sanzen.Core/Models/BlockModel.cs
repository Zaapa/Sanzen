namespace Sanzen.Core.Models;

/// <summary>
/// Un modello Blockbench letto e controllato (ARCHITETTURA §7.4), nelle unità del file: solo ciò che
/// entra nella scena. Il padre di un osso viene sempre prima dei figli.
/// </summary>
public sealed record BlockModel(
    string FileName,
    IReadOnlyList<ModelBone> Bones,
    IReadOnlyList<ModelCube> Cubes,
    IReadOnlyList<ModelLocator> Locators,
    IReadOnlyList<ModelTexture> Textures,
    IReadOnlyList<ModelAnimation> Animations)
{
    /// <summary>Vero se il modello ha più di un osso, e quindi uno scheletro; se no è una mesh statica.</summary>
    public bool HasSkeleton => Bones.Count > 1;

    /// <summary>Vero per un pezzo d'ambiente (<c>amb_*</c>): le sue texture si guardano di taglio e vogliono le mipmap (A-35).</summary>
    public bool IsEnvironment => FileName.StartsWith("amb_", StringComparison.Ordinal);

    /// <summary>Vero per un vestito o una capigliatura (<c>abito_*</c>, SNZ-121): segue le ossa del corpo base, quindi ha le stesse.</summary>
    public bool IsWearable => FileName.StartsWith("abito_", StringComparison.Ordinal);
}
