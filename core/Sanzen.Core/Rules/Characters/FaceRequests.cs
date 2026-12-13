using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Che cosa l'ospite accetta quando un client chiede una faccia per il suo personaggio (SNZ-147): un'espressione dei dati (o
/// nessuna, se parla soltanto), durate fra 0 e <c>face.maxSeconds</c>, e non più di una richiesta ogni <c>face.requestSeconds</c>.
/// </summary>
public sealed class FaceRequests(ContentDb content)
{
    private readonly Dictionary<int, long> _last = [];

    /// <summary>Che cosa non va in una faccia, chiunque la chieda; <c>null</c> se va bene.</summary>
    public string? Problem(string? expression, double seconds, FaceLook look, double talkSeconds)
    {
        if (!IsDuration(seconds) || !IsDuration(talkSeconds))
        {
            return "durata non ammessa";
        }

        if (expression is null ? talkSeconds <= 0 : !content.Contains(new ExpressionId(expression)))
        {
            return "espressione sconosciuta";
        }

        return Enum.IsDefined(look) ? null : "sguardo sconosciuto";

        bool IsDuration(double value) => value >= 0 && value <= content.Parameters.Face.MaxSeconds;
    }

    /// <summary>Perché la richiesta del peer non passa, o <c>null</c> se passa: allora conta per il limite di frequenza.</summary>
    public string? WhyNot(int peer, string? expression, double seconds, FaceLook look, double talkSeconds, long nowMsec)
    {
        if (Problem(expression, seconds, look, talkSeconds) is { } problem)
        {
            return problem;
        }

        if (_last.TryGetValue(peer, out var last) && nowMsec - last < content.Parameters.Face.RequestSeconds * 1000)
        {
            return "troppo spesso";
        }

        _last[peer] = nowMsec;
        return null;
    }

    /// <summary>Il peer è uscito.</summary>
    public void Forget(int peer) => _last.Remove(peer);
}
