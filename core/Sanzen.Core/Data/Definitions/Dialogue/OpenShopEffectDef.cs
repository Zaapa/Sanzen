namespace Sanzen.Core.Data.Definitions.Dialogue;

/// <summary>
/// L'effetto <c>open_shop</c>: apre il negozio dell'NPC che parla. Finché il negozio non c'è (T-032) apre un segnaposto.
/// </summary>
public sealed record OpenShopEffectDef : DialogueEffectDef
{
    public const string Name = "open_shop";

    public override string TypeName => Name;
}
