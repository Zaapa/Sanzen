namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Il <c>memberId</c> come si scrive in un registro (SNZ-292, SV-2 e L-1 del parere di sicurezza): con le iscrizioni chiuse il
/// <c>memberId</c> è ciò che apre un personaggio, e i registri si copiano per chiedere aiuto. Si scrivono solo le prime 8 cifre,
/// che bastano a riconoscere un membro fra pochi amici e non bastano a entrare al suo posto.
/// </summary>
public static class MemberTag
{
    /// <summary>Quante cifre esadecimali del <c>memberId</c> vanno nel registro.</summary>
    public const int Digits = 8;

    /// <summary>Le prime <see cref="Digits"/> cifre del <c>memberId</c>, seguite da «…».</summary>
    public static string Of(Guid memberId) => string.Concat(memberId.ToString("N").AsSpan(0, Digits), "…");
}
