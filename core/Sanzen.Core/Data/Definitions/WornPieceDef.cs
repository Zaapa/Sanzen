using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Un pezzo che si vede sul personaggio quando indossa l'oggetto (SNZ-209, <c>wear</c> in <c>oggetti.json</c>): il modello
/// <c>asset/modelli/&lt;model&gt;.bbmodel</c>, montato sul socket del corpo base, coi suoi colori. Un oggetto può averne più d'uno (gli schinieri,
/// uno per gamba) o nessuno: allora non si vede.
/// </summary>
/// <param name="Socket">Il socket del corpo base, col nome intero (<c>socket_busto</c>).</param>
/// <param name="Model">Il nome del modello, senza cartella né estensione.</param>
public sealed record WornPieceDef(string Socket, string Model)
{
    /// <summary>L'inizio del nome di ogni socket.</summary>
    public const string SocketPrefix = "socket_";

    public void Validate(ValidationScope scope, string field)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (string.IsNullOrEmpty(Socket) || !Socket.StartsWith(SocketPrefix, StringComparison.Ordinal))
        {
            scope.Report($"{field}.socket", ContentErrorCodes.InvalidValue, $"'{Socket}' non è il nome di un socket ({SocketPrefix}…)");
        }

        if (string.IsNullOrEmpty(Model))
        {
            scope.Report($"{field}.model", ContentErrorCodes.InvalidValue, "\"\"");
        }
    }
}
