namespace Sanzen.Core.Data.Graphics;

/// <summary>
/// La vista nei piani del dungeon (<c>dungeon</c> in <c>grafica.json</c>, SNZ-266): lì si è fra muri, quindi la distanza è la più corta fra
/// quella scelta e <paramref name="View"/>, e oltre la zona in cui si è si disegnano solo le zone a non più di <paramref name="LinksSeen"/>
/// collegamenti (<c>FloorSight</c>).
/// </summary>
public sealed record DungeonView(ViewRange View, int LinksSeen);
