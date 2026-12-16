namespace Sanzen.Core.Data.Parameters;

/// <summary>La morte, la rinascita e il ritorno dal vuoto (<c>death</c> in <c>parametri.json</c>, SNZ-42, SNZ-114).</summary>
/// <param name="RespawnSeconds">Quanti secondi passano dalla morte alla rinascita al letto del campo base; maggiore di 0.</param>
/// <param name="CorpseDays">Per quanti giorni di gioco resta il corpo fuori dal dungeon, se nessuno lo svuota; intero maggiore di 0.</param>
/// <param name="BedClearance">
/// Quanto spazio libero serve attorno al punto in cui si rinasce accanto al letto, in metri dal centro a ogni lato; maggiore di 0.
/// </param>
/// <param name="VoidDepth">
/// Quanto sotto il fondo di un luogo, in metri, si è caduti nel vuoto (SNZ-114): chi è più in basso torna al campo base; maggiore di 0.
/// </param>
public sealed record DeathParameters(double RespawnSeconds, int CorpseDays, float BedClearance, float VoidDepth);
