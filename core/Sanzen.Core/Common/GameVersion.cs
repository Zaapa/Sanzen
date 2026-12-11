namespace Sanzen.Core.Common;

/// <summary>
/// La versione del gioco (ARCHITETTURA §6.5, §11.5): la scrive il salvataggio e la confronta
/// l'ingresso in una partita online, dove una versione diversa da quella dell'ospite è rifiutata con
/// «Versione diversa» (RF-08). Si alza a ogni build che si distribuisce agli amici.
/// </summary>
public static class GameVersion
{
    public const string Current = "0.1.0";
}
