namespace Sanzen.Core.Net.Relay;

/// <summary>
/// I permessi del file con la chiave del server dedicato (SNZ-292, K-4 del parere di sicurezza): su Linux il server non parte se il
/// file è leggibile, scrivibile o eseguibile dal gruppo o da altri. Se il server lo legge e il gruppo e gli altri non hanno permessi,
/// il file è del suo utente. Su Windows i permessi non sono questi, e il controllo non si fa.
/// </summary>
public static class KeyFilePermissions
{
    private const UnixFileMode Others =
        UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute
        | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;

    /// <summary>Il motivo per cui il file non va, senza il suo contenuto; <c>null</c> se va bene.</summary>
    public static string? Problem(UnixFileMode mode, string file) => (mode & Others) == 0
        ? null
        : $"il file della chiave {file} è leggibile o scrivibile da altri utenti (permessi {Octal(mode)}): solo il suo utente deve leggerlo. "
            + $"Sistemalo con: sudo chown sanzen-server:sanzen-server {file} && sudo chmod 0400 {file}";

    private static string Octal(UnixFileMode mode) => Convert.ToString((int)mode & 0x1FF, 8).PadLeft(4, '0');
}
