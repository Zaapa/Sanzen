using Sanzen.Core.Net.Relay;

namespace Sanzen.Core.Tests.Net;

/// <summary>SNZ-292 (K-4): il server non parte se il file della chiave lo può leggere o scrivere un altro utente; il motivo non porta la chiave.</summary>
public sealed class KeyFilePermissionsTests
{
    [Theory]
    [InlineData(UnixFileMode.UserRead)]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite)]
    public void OnlyTheOwner_IsFine(UnixFileMode mode) => Assert.Null(KeyFilePermissions.Problem(mode, "/var/lib/sanzen-server/chiave-server"));

    [Theory]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.GroupRead, "0440")]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherRead, "0604")]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.GroupWrite, "0420")]
    public void ReadableByOthers_IsRefused_WithTheCommandToFixIt(UnixFileMode mode, string octal)
    {
        var problem = KeyFilePermissions.Problem(mode, "/var/lib/sanzen-server/chiave-server");

        Assert.NotNull(problem);
        Assert.Contains(octal, problem, StringComparison.Ordinal);
        Assert.Contains("chmod 0400 /var/lib/sanzen-server/chiave-server", problem, StringComparison.Ordinal);
    }
}
