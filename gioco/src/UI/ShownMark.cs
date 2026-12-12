using System;
using Sanzen.Core.Rules.Characters;
using CoreVector2 = System.Numerics.Vector2;

namespace Sanzen.UI;

/// <summary>Un segno a schermo in questo fotogramma: lo decide <see cref="OffscreenMarks"/>, lo disegna <see cref="MarkPainter"/>.</summary>
/// <param name="Kind">Che segno è.</param>
/// <param name="Box">Lo spazio che occupa, in pixel; per un colpo, quello dell'arco intero.</param>
public readonly record struct ShownMark(MarkKind Kind, ScreenBox Box)
{
    /// <summary>Di chi è, per un compagno.</summary>
    public Guid Who { get; init; }

    /// <summary>Il lato dello schermo, per i segni sul bordo.</summary>
    public ScreenSide Side { get; init; }

    /// <summary>Verso dove punta, dal centro dello schermo, per i segni sul bordo.</summary>
    public CoreVector2 Direction { get; init; }

    /// <summary>Da dove arriva un colpo, in radianti: 0 davanti, positivo a destra (<see cref="ScreenView.BearingOf"/>).</summary>
    public float Bearing { get; init; }

    /// <summary>Quanto si vede ancora un colpo, da 1 a 0.</summary>
    public float Strength { get; init; }

    /// <summary>Il testo, già nella lingua scelta.</summary>
    public string? Text { get; init; }

    /// <summary>La vita di un compagno, da 0 a 1; sotto zero se non se ne sa ancora niente, e la barra non c'è.</summary>
    public float Health { get; init; }
}
