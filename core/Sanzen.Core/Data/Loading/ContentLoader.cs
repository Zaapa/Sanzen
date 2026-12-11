using Sanzen.Core.Common;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Loading;

/// <summary>
/// Il caricamento dei dati di gioco all'avvio (ARCHITETTURA §11.2, §11.5): legge ogni file del
/// catalogo nel suo registro, poi valida riferimenti e regole dei tipi su tutti i registri insieme, e
/// calcola <c>contentHash</c>. Gli errori si raccolgono tutti: un risultato non riuscito li ha tutti.
/// </summary>
public static class ContentLoader
{
    /// <summary>I parametri globali (T-002): entrano nell'impronta, se ci sono.</summary>
    public const string ParametersFile = "parametri.json";

    public static Result<ContentDb> Load(IContentSource source) => Load(source, ContentCatalog.Standard);

    public static Result<ContentDb> Load(IContentSource source, ContentCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(catalog);

        var errors = new List<ContentError>();
        var visuals = new List<VisualReference>();
        var hashed = new List<(string Name, string Text)>();
        var registries = new List<IRegistry>();

        if (source.TryReadText(ParametersFile, out var parameters))
        {
            hashed.Add((ParametersFile, parameters));
        }

        foreach (var file in catalog.Files)
        {
            if (!source.TryReadText(file.FileName, out var text))
            {
                errors.Add(new ContentError(file.FileName, string.Empty, string.Empty, ContentErrorCodes.MissingFile, file.FileName));
                registries.Add(file.Empty());
                continue;
            }

            hashed.Add((file.FileName, text));
            registries.Add(file.Read(text, errors, visuals));
        }

        var content = new ContentDb(registries, ContentHash.Compute(hashed), visuals);
        foreach (var file in catalog.Files)
        {
            file.Validate(content, errors);
        }

        return errors.Count == 0 ? Result<ContentDb>.Success(content) : Result<ContentDb>.Failure(errors);
    }
}
