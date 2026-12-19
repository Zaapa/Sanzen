using Sanzen.Core.Common;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Loading;

/// <summary>
/// Il caricamento dei dati di gioco all'avvio (ARCHITETTURA §11.2, §11.5): legge i parametri globali
/// (<see cref="ParametersFile"/>, T-002) e ogni file del catalogo nel suo registro, poi valida riferimenti e regole dei tipi su tutti i registri insieme, e
/// calcola <c>contentHash</c>. Gli errori si raccolgono tutti: un risultato non riuscito li ha tutti.
/// </summary>
public static class ContentLoader
{
    /// <summary>I parametri globali (T-002): obbligatori, ed entrano nell'impronta.</summary>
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

        GameParameters? parameters = null;
        if (source.TryReadText(ParametersFile, out var parametersText))
        {
            hashed.Add((ParametersFile, parametersText));
            parameters = ParametersReader.Read(ParametersFile, parametersText, errors);
        }
        else
        {
            errors.Add(new ContentError(ParametersFile, string.Empty, string.Empty, ContentErrorCodes.MissingFile, ParametersFile));
        }

        // SNZ-22: la difficoltà secondo i giocatori. Senza il file non c'è adattamento (le prove che non lo scrivono); se c'è, entra
        // nell'impronta e un errore ferma l'avvio come negli altri file.
        var difficulty = PlayerDifficulty.Neutral;
        if (source.TryReadText(PlayerDifficulty.FileName, out var difficultyText))
        {
            hashed.Add((PlayerDifficulty.FileName, difficultyText));
            difficulty = PlayerDifficultyReader.Read(difficultyText, errors) ?? PlayerDifficulty.Neutral;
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

        var content = new ContentDb(registries, parameters, ContentHash.Compute(hashed), visuals, difficulty);
        foreach (var file in catalog.Files)
        {
            file.Validate(content, errors);
        }

        QuestBandCheck.Check(content, errors);
        QuestBandCheck.CheckCoin(content, ParametersFile, errors);

        return errors.Count == 0 ? Result<ContentDb>.Success(content) : Result<ContentDb>.Failure(errors);
    }
}
