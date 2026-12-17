namespace Sanzen.Core.Models;

/// <summary>
/// Che cosa fa la pergamena della mappa del dungeon (SNZ-243) durante i gesti di <see cref="CharacterMotion"/>: se si vede e quanto è aperta, da 0
/// (arrotolata, i rulli che si toccano) a 1 (aperta). Con <c>map_draw</c> compare arrotolata a <see cref="ShowAt"/> e si apre da
/// <see cref="OpenFrom"/> in <see cref="OpenSeconds"/>; con <c>map_hold</c> è aperta; con <c>map_stow</c> si chiude dall'inizio in
/// <see cref="OpenSeconds"/> e sparisce a <see cref="HideAt"/>. Apre e chiude partendo e arrivando piano. Sono presentazione, legate alle clip
/// di <c>base_animazioni.bbmodel</c>: i valori stanno in <c>gioco/scenes/gameplay/map_scroll.tscn</c>.
/// </summary>
/// <param name="ShowAt">In <c>map_draw</c>, quando la pergamena compare in mano, in secondi.</param>
/// <param name="OpenFrom">In <c>map_draw</c>, quando le mani cominciano ad aprirla.</param>
/// <param name="OpenSeconds">In quanto si apre, e in <c>map_stow</c> in quanto si chiude.</param>
/// <param name="HideAt">In <c>map_stow</c>, quando sparisce.</param>
public sealed record MapScrollOpening(float ShowAt, float OpenFrom, float OpenSeconds, float HideAt)
{
    /// <summary>La pergamena al punto <paramref name="time"/> del gesto <paramref name="gesture"/> (<see cref="CharacterMotion.MapGesture"/>).</summary>
    public (bool IsShown, float Openness) At(string? gesture, float time) => gesture switch
    {
        CharacterMotion.MapDraw => (time >= ShowAt, Smooth((time - OpenFrom) / OpenSeconds)),
        CharacterMotion.MapHold => (true, 1f),
        CharacterMotion.MapStow => (time < HideAt, 1f - Smooth(time / OpenSeconds)),
        _ => (false, 0f),
    };

    private static float Smooth(float share)
    {
        var x = float.IsNaN(share) ? 1f : Math.Clamp(share, 0f, 1f);
        return x * x * (3f - (2f * x));
    }
}
