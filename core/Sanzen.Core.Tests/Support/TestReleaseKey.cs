using System.Security.Cryptography;
using System.Text;

namespace Sanzen.Core.Tests.Support;

/// <summary>
/// La chiave di prova degli aggiornamenti (ARCHITETTURA §12.3, K-6, regola 70): una coppia ECDSA P-256
/// creata in memoria a ogni corsa dei test, mai scritta su disco né nel repository. Firma come
/// <c>strumenti/firma-rilascio</c>: SHA-256, DER, in base64 su una riga col suo a capo.
/// </summary>
internal sealed class TestReleaseKey : IDisposable
{
    public TestReleaseKey() => Key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

    public ECDsa Key { get; }

    public string PublicPem => Key.ExportSubjectPublicKeyInfoPem();

    public byte[] SignDer(byte[] data) =>
        Key.SignData(data, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);

    /// <summary>Il file <c>aggiornamento.firma</c> per questi byte.</summary>
    public byte[] SignatureFile(byte[] data) => Encoding.ASCII.GetBytes(Convert.ToBase64String(SignDer(data)) + "\n");

    public void Dispose() => Key.Dispose();
}
