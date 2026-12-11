using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di una classe, da <c>gioco/dati/classi.json</c> (ARCHITETTURA §8.1). Porta i <c>tags</c>
/// (<c>melee</c>, <c>ranged</c>…) con cui le armi e le armature dicono chi le indossa (T-015, §11.6); gli
/// altri campi li aggiungono le card che li usano (T-019 e T-020), con la loro validazione.
/// </summary>
public sealed record ClassDef(ClassId Id) : IContentDef<ClassId>
{
    /// <summary>La forma di un tag: quella degli ID (ARCHITETTURA §11.2).</summary>
    public const string TagPattern = ContentIdFormat.Pattern;

    /// <summary>I tag della classe, confrontati con <see cref="ItemDef.ClassTags"/>; vuoto se non ne ha.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    public static bool IsValidTag(string? tag) => ContentIdFormat.IsValid(tag);

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        for (var index = 0; index < Tags.Count; index++)
        {
            if (!IsValidTag(Tags[index]))
            {
                scope.Report($"tags[{index}]", ContentErrorCodes.InvalidValue, $"'{Tags[index]}' non è un tag ({TagPattern})");
            }
        }
    }
}
