namespace Sanzen.Gameplay;

/// <summary>
/// Un'entità che non è un personaggio e porta sopra di sé un segno che tutti devono vedere, in un byte (SNZ-234): l'icona dell'attenzione di un
/// nemico. Lo decide chi la fa pensare; la rete lo porta con lo stato dell'entità, solo quando cambia, e chi guarda lo rimette qui.
/// </summary>
public interface IShownMark
{
    /// <summary>Il segno in un byte: chi decide lo legge per mandarlo, chi guarda lo scrive quando arriva.</summary>
    byte Mark { get; set; }
}
