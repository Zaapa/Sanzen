namespace Sanzen.Gameplay;

/// <summary>
/// Un'entità che non è un personaggio ma fa gesti che tutti devono vedere (SNZ-21): l'attacco di un nemico. Chi decide conta i gesti
/// cominciati; la rete li porta come i salti dei personaggi, e chi guarda ne fa partire uno quando il numero cambia.
/// </summary>
public interface IShownGestures
{
    /// <summary>Quanti gesti sono cominciati, modulo 256: quando cambia ne è cominciato un altro.</summary>
    byte Gestures { get; set; }
}
