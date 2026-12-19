using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// La run nel dungeon di un personaggio salvato, se ne ha una aperta (SNZ-347, dalla versione 21): <c>{ "class": "warrior", "floors": 1, "kills": 15,
/// "boss": false }</c>, la classe della run e che cosa ha dato finora. Chi esce dalla partita a metà run la ritrova rientrando; finita, non c'è più
/// (<c>null</c>), e i suoi punti stanno già nelle classi. Le regole sono in <c>Rules/Characters</c> (<c>ClassRun</c>); il passaggio fra le due forme
/// sta in Godot, perché <c>Save</c> non usa <c>Rules</c> (§11.4).
/// </summary>
public sealed record CampaignClassRun(ClassId Class, int Floors, int Kills, bool Boss);
