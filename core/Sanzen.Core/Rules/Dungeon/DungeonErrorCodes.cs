namespace Sanzen.Core.Rules.Dungeon;

/// <summary>I codici degli errori del gruppo di stanze e della composizione (SNZ-39).</summary>
public static class DungeonErrorCodes
{
    /// <summary>Il file del gruppo non è JSON, o non ha la forma di §11.2.</summary>
    public const string InvalidGroup = "invalid_room_group";

    /// <summary>Un pezzo del gruppo non ha il suo <c>.livello</c> nella cartella.</summary>
    public const string UnknownRoom = "unknown_room";

    /// <summary>Un pezzo del gruppo, o il gruppo intero, non permette di comporre un piano.</summary>
    public const string InvalidPiece = "invalid_room_piece";

    /// <summary>Il bioma sceglie un compositore che nessuno ha registrato.</summary>
    public const string UnknownComposer = "unknown_composer";

    /// <summary>Il gruppo di stanze che un tema del piano nomina non è fra quelli dati al compositore (SNZ-186).</summary>
    public const string MissingGroup = "missing_room_group";

    /// <summary>Il piano chiesto non è fra quelli del bioma.</summary>
    public const string FloorOutOfRange = "floor_out_of_range";

    /// <summary>Coi pezzi e i parametri dati il compositore non trova un piano che rispetti tutte le regole.</summary>
    public const string NoLayout = "no_layout";

    /// <summary>In tutti i tentativi i pezzi del piano composto non stanno nel mondo senza sovrapporsi (SNZ-170).</summary>
    public const string NoPlace = "no_floor_place";
}
