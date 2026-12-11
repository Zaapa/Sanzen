using Godot;
using Sanzen.Core.Common;
using CoreError = Sanzen.Core.Common.Error;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Gameplay;

/// <summary>
/// PROVVISORIO (T-004, in attesa di T-002/SNZ-2): legge i parametri del movimento dal file unico
/// <c>res://dati/parametri_provvisori.json</c>. Quando arriva <c>parametri.json</c> col suo
/// caricamento all'avvio, il personaggio li riceve da lì e questa classe sparisce.
/// </summary>
public static class ProvisionalParameters
{
    private const string DataDirectory = "res://dati";

    public static Result<MovementParameters> LoadMovement()
    {
        var path = $"{DataDirectory}/{MovementParameters.ProvisionalFile}";
        if (!FileAccess.FileExists(path))
        {
            return Result<MovementParameters>.Failure([new CoreError(MovementParameters.InvalidParameter, $"{path} non c'e'")]);
        }

        return MovementParameters.FromJson(FileAccess.GetFileAsString(path));
    }
}
