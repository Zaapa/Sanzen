using System.Text;
using Sanzen.Core.Tests.Support;
using Sanzen.Core.Update;

namespace Sanzen.Core.Tests.Update;

// ARCHITETTURA §12.4 (M-1…M-5, K-5, G-7): l'ordine fisso dei controlli sul manifesto firmato.
public sealed class ManifestVerifierTests : IDisposable
{
    private static readonly UpdateLimits Limits = new(MaxManifestBytes: 4096, MaxFiles: 3, MaxFileBytes: 1000, MaxTotalBytes: 1500, FreeSpaceFactor: 2);

    private static readonly string HashA = new('a', 64);

    private static readonly string HashB = new('b', 64);

    private readonly TestReleaseKey _key = new();

    private static GameVersionNumber Current => Version("0.1.0");

    public void Dispose() => _key.Dispose();

    [Fact]
    public void ASignedManifestInTheForm_IsRead()
    {
        var result = VerifySigned(Manifest());

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors));
        var manifest = result.Value;
        Assert.Equal(1, manifest.Format);
        Assert.Equal("0.2.0", manifest.GameVersion);
        Assert.Equal(18, manifest.ProtocolVersion);
        Assert.Equal(HashA, manifest.ContentHash);
        Assert.Equal(new ManifestZip("Sanzen-windows-0.2.0.zip", 700, HashB), manifest.Zip);
        Assert.Equal(
            [new ManifestFile("Sanzen.exe", 600, HashA), new ManifestFile("data_Sanzen/Sanzen.dll", 400, HashB)],
            manifest.Files);
        Assert.Equal(1000, manifest.TotalBytes);
    }

    // M-1 (1): i tetti prima di tutto, anche prima della firma.
    [Fact]
    public void AManifestOverTheLimit_IsRefusedBeforeTheSignature()
    {
        var big = Encoding.UTF8.GetBytes(Manifest().Replace("\"formato\"", new string(' ', 5000) + "\"formato\"", StringComparison.Ordinal));

        AssertRefused(UpdateErrorCodes.ManifestTooLarge, Verify(big, _key.SignatureFile(big)));
        AssertRefused(UpdateErrorCodes.ManifestTooLarge, Verify([], _key.SignatureFile([])));
    }

    [Fact]
    public void ASignatureFileNotInTheForm_IsRefused()
    {
        var bytes = Encoding.UTF8.GetBytes(Manifest());
        var file = Encoding.ASCII.GetString(_key.SignatureFile(bytes)).Replace("\n", "\r\n", StringComparison.Ordinal);

        AssertRefused(UpdateErrorCodes.SignatureInvalid, Verify(bytes, Encoding.ASCII.GetBytes(file)));
    }

    // M-1 (2): la firma sui byte grezzi, prima di leggere il JSON e le versioni.
    [Fact]
    public void ABadSignature_IsRefusedBeforeTheJson()
    {
        var notJson = Encoding.UTF8.GetBytes("{ non è JSON");
        var oldVersion = Encoding.UTF8.GetBytes(Manifest(gameVersion: "0.0.1"));

        AssertRefused(UpdateErrorCodes.SignatureInvalid, Verify(notJson, _key.SignatureFile(Encoding.UTF8.GetBytes(Manifest()))));
        AssertRefused(UpdateErrorCodes.SignatureInvalid, Verify(oldVersion, _key.SignatureFile(Encoding.UTF8.GetBytes(Manifest()))));
    }

    [Fact]
    public void OneByteChangedAfterSigning_IsRefused()
    {
        var bytes = Encoding.UTF8.GetBytes(Manifest());
        var signature = _key.SignatureFile(bytes);
        var changed = Encoding.UTF8.GetBytes(Manifest().Replace("600", "601", StringComparison.Ordinal));

        AssertRefused(UpdateErrorCodes.SignatureInvalid, Verify(changed, signature));
    }

    // K-5: vale solo la chiave del gioco; il manifesto non ne porta un'altra.
    [Fact]
    public void AManifestSignedByAnotherKey_IsRefused()
    {
        using var other = new TestReleaseKey();
        var bytes = Encoding.UTF8.GetBytes(Manifest());

        AssertRefused(UpdateErrorCodes.SignatureInvalid, Verify(bytes, other.SignatureFile(bytes)));
    }

    [Fact]
    public void AManifestCarryingAKey_IsRefused()
    {
        var withKey = Manifest().Replace("\"formato\": 1,", $"\"formato\": 1, \"chiave\": \"{_key.PublicPem.ReplaceLineEndings("\\n")}\",", StringComparison.Ordinal);

        AssertRefused(UpdateErrorCodes.ManifestInvalid, VerifySigned(withKey));
    }

    // M-1 (3): il JSON solo dopo la firma, nella forma di §12.4.
    [Theory]
    [InlineData("\"formato\": 1", "\"formato\": 2")]
    [InlineData("\"formato\": 1,", "")]
    [InlineData("\"protocolVersion\": 18", "\"protocolVersion\": \"18\"")]
    [InlineData("\"contentHash\": \"aaaa", "\"contentHash\": \"AAAA")]
    [InlineData("\"contentHash\": \"aaaa", "\"contentHash\": \"aaa")]
    [InlineData("\"sha256\": \"bbbb", "\"sha256\": \"gbbb")]
    [InlineData("\"byte\": 600", "\"byte\": -1")]
    [InlineData("\"byte\": 700", "\"byte\": null")]
    [InlineData("\"percorso\": \"Sanzen.exe\"", "\"percorso\": null")]
    [InlineData("\"nome\":", "\"name\":")]
    [InlineData("\"formato\": 1,", "\"formato\": 1, \"formato\": 1,")]
    public void ASignedManifestNotInTheForm_IsRefused(string valid, string wrong)
    {
        var text = Manifest();
        Assert.Contains(valid, text, StringComparison.Ordinal);

        AssertRefused(UpdateErrorCodes.ManifestInvalid, VerifySigned(ReplaceFirst(text, valid, wrong)));
    }

    [Fact]
    public void ASignedManifestWithABom_IsRefused()
    {
        byte[] bytes = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes(Manifest())];

        AssertRefused(UpdateErrorCodes.ManifestInvalid, Verify(bytes, _key.SignatureFile(bytes)));
    }

    [Fact]
    public void ASignedManifestThatIsNotJson_IsRefused()
    {
        AssertRefused(UpdateErrorCodes.ManifestInvalid, VerifySigned("{ non è JSON"));
        AssertRefused(UpdateErrorCodes.ManifestInvalid, VerifySigned("null"));
    }

    // M-2: mai all'indietro, e uguale al server.
    [Theory]
    [InlineData("0.1.0")]
    [InlineData("0.0.9")]
    public void AVersionNotHigherThanTheGame_IsRefused(string version)
    {
        AssertRefused(UpdateErrorCodes.VersionNotNewer, VerifySigned(Manifest(gameVersion: version), server: version));
    }

    [Fact]
    public void AVersionHigherButNotTheServers_IsRefused()
    {
        AssertRefused(UpdateErrorCodes.VersionNotServer, VerifySigned(Manifest(gameVersion: "0.3.0"), server: "0.2.0"));
    }

    [Fact]
    public void TheComparison_IsAsNumbers()
    {
        var result = ManifestVerifier.Verify(
            Encoding.UTF8.GetBytes(Manifest(gameVersion: "0.10.0")),
            _key.SignatureFile(Encoding.UTF8.GetBytes(Manifest(gameVersion: "0.10.0"))),
            _key.Key,
            Version("0.9.0"),
            "0.10.0",
            Limits);

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors));
    }

    // G-7: la versione del server si controlla nella forma.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0.2.0/../../x")]
    [InlineData("v0.2.0")]
    [InlineData("0.2.0 ")]
    public void AServerVersionNotInTheForm_IsRefused(string? server)
    {
        AssertRefused(UpdateErrorCodes.VersionInvalid, VerifySigned(Manifest(), server: server));
    }

    [Theory]
    [InlineData("0.2")]
    [InlineData("0.02.0")]
    [InlineData("0.2.0-rc1")]
    public void AManifestVersionNotInTheForm_IsRefused(string version)
    {
        AssertRefused(UpdateErrorCodes.VersionInvalid, VerifySigned(Manifest(gameVersion: version)));
    }

    // M-3: i percorsi dei file e il nome dello zip.
    [Theory]
    [InlineData("Sanzen.exe", "../Sanzen.exe")]
    [InlineData("Sanzen.exe", "precedente/Sanzen.exe")]
    [InlineData("Sanzen.exe", "Sanzen.console.exe")]
    [InlineData("Sanzen.exe", "DATA_SANZEN/sanzen.dll")]
    [InlineData("Sanzen-windows-0.2.0.zip", "zip/Sanzen.zip")]
    [InlineData("Sanzen-windows-0.2.0.zip", "CON.zip")]
    public void AForbiddenPath_IsRefused(string valid, string wrong)
    {
        AssertRefused(UpdateErrorCodes.PathInvalid, VerifySigned(Manifest().Replace($"\"{valid}\"", $"\"{wrong}\"", StringComparison.Ordinal)));
    }

    // M-4: i tetti sul numero dei file e sui byte.
    [Fact]
    public void TooManyFiles_AreRefused()
    {
        var files = string.Join(", ", Enumerable.Range(1, 4).Select(i => $"{{ \"percorso\": \"f{i}\", \"byte\": 1, \"sha256\": \"{HashA}\" }}"));

        AssertRefused(UpdateErrorCodes.LimitsExceeded, VerifySigned(Manifest(files: files)));
    }

    [Fact]
    public void NoFiles_AreRefused()
    {
        AssertRefused(UpdateErrorCodes.LimitsExceeded, VerifySigned(Manifest(files: string.Empty)));
    }

    [Theory]
    [InlineData("\"byte\": 600", "\"byte\": 1001")]
    [InlineData("\"byte\": 600", "\"byte\": 999999999999999")]
    [InlineData("\"byte\": 400", "\"byte\": 901")]
    [InlineData("\"byte\": 700", "\"byte\": 0")]
    [InlineData("\"byte\": 700", "\"byte\": 1501")]
    public void BytesOverTheLimits_AreRefused(string valid, string wrong)
    {
        AssertRefused(UpdateErrorCodes.LimitsExceeded, VerifySigned(ReplaceFirst(Manifest(), valid, wrong)));
    }

    [Fact]
    public void AForbiddenPathAndTooManyBytes_SayThePathFirst()
    {
        var text = ReplaceFirst(Manifest(), "\"byte\": 600", "\"byte\": 5000").Replace("\"Sanzen.exe\"", "\"../x\"", StringComparison.Ordinal);

        AssertRefused(UpdateErrorCodes.PathInvalid, VerifySigned(text));
    }

    private static string Manifest(string gameVersion = "0.2.0", string? files = null)
    {
        files ??= $$"""
            { "percorso": "Sanzen.exe", "byte": 600, "sha256": "{{HashA}}" },
                { "percorso": "data_Sanzen/Sanzen.dll", "byte": 400, "sha256": "{{HashB}}" }
            """;
        return $$"""
            {
              "formato": 1,
              "gameVersion": "{{gameVersion}}",
              "protocolVersion": 18,
              "contentHash": "{{HashA}}",
              "zip": { "nome": "Sanzen-windows-0.2.0.zip", "byte": 700, "sha256": "{{HashB}}" },
              "file": [
                {{files}}
              ]
            }

            """;
    }

    private Sanzen.Core.Common.Result<UpdateManifest> VerifySigned(string text, string? server = "0.2.0")
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        return ManifestVerifier.Verify(bytes, _key.SignatureFile(bytes), _key.Key, Current, server, Limits);
    }

    private Sanzen.Core.Common.Result<UpdateManifest> Verify(byte[] manifest, byte[] signature) =>
        ManifestVerifier.Verify(manifest, signature, _key.Key, Current, "0.2.0", Limits);

    private static void AssertRefused(string code, Sanzen.Core.Common.Result<UpdateManifest> result)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal(code, Assert.Single(result.Errors).Code);
    }

    private static GameVersionNumber Version(string text)
    {
        Assert.True(GameVersionNumber.TryParse(text, out var version), text);
        return version;
    }

    private static string ReplaceFirst(string text, string valid, string wrong)
    {
        var at = text.IndexOf(valid, StringComparison.Ordinal);
        Assert.True(at >= 0, valid);
        return string.Concat(text.AsSpan(0, at), wrong, text.AsSpan(at + valid.Length));
    }
}
