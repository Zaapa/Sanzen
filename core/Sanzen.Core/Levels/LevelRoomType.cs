namespace Sanzen.Core.Levels;

/// <summary>La tipologia che una stanza del dungeon dichiara nella riga <c>tipo</c> (SNZ-168), con quella riga: la nomina l'errore se non c'è.</summary>
public sealed record LevelRoomType(string Name, int Line);
