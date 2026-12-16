namespace Sanzen.Core.Data.Parameters;

/// <summary>La morte e la rinascita (<c>death</c> in <c>parametri.json</c>, SNZ-42).</summary>
/// <param name="RespawnSeconds">Quanti secondi passano dalla morte alla rinascita al letto del campo base; maggiore di 0.</param>
/// <param name="CorpseDays">Per quanti giorni di gioco resta il corpo fuori dal dungeon, se nessuno lo svuota; intero maggiore di 0.</param>
/// <param name="BedClearance">
/// Quanto spazio libero serve attorno al punto in cui si rinasce accanto al letto, in metri dal centro a ogni lato; maggiore di 0.
/// </param>
public sealed record DeathParameters(double RespawnSeconds, int CorpseDays, float BedClearance);
