namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// La mappa del dungeon in mano (SNZ-243): col suo tasto il personaggio estrae la pergamena e la tiene con due mani, e con lo stesso tasto la
/// ripone. Si estrae solo dove c'è una mappa (in un piano del dungeon) e da chi può muoversi: né da morto né a terra (KO); chi muore, cade a
/// terra o esce dal piano la ripone. Con la mappa in mano si cammina, alla velocità di sempre (<see cref="Gait.Map"/>;
/// la persona, 17/12/2026: «no la velocità resta la stessa»), e non si fa altro: niente corsa, salti, scivolate, scatti, colpi, abilità né scudo (<see cref="AllowsActions"/>).
/// </summary>
public sealed class MapHold
{
    /// <summary>Se la pergamena è in mano.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Se si può correre, saltare, scivolare, scattare, colpire, usare un'abilità o alzare lo scudo: solo con la mappa riposta.</summary>
    public bool AllowsActions => !IsOpen;

    /// <summary>Il tasto della mappa: la ripone se è in mano; se no la estrae, se <paramref name="canOpen"/>. Vero se è cambiato qualcosa.</summary>
    /// <param name="canOpen">Si è in un piano del dungeon, vivi e in piedi.</param>
    public bool Toggle(bool canOpen)
    {
        if (!IsOpen && !canOpen)
        {
            return false;
        }

        IsOpen = !IsOpen;
        return true;
    }

    /// <summary>A ogni passo: se non si può più tenere (morto, a terra, fuori dal piano) si ripone. Vero se è stata riposta adesso.</summary>
    /// <param name="canHold">Si è ancora in un piano del dungeon, vivi e in piedi.</param>
    public bool Keep(bool canHold)
    {
        if (!IsOpen || canHold)
        {
            return false;
        }

        IsOpen = false;
        return true;
    }
}
