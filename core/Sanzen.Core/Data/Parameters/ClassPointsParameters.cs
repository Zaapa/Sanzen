namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// I punti di classe a fine run (<c>classPoints</c> in <c>parametri.json</c>, SNZ-347, D-90, RF-138; la regola è della proposta approvata,
/// docs/proposte/ALBERI_CLASSE.md §3). Ogni run dà punti solo alla classe con cui si è fatta.
/// </summary>
/// <param name="PerFloor">I punti per ogni piano nuovo raggiunto nella run, scendendo dalla scala al piano dopo; da 0.</param>
/// <param name="KillsPerPoint">Ogni quanti nemici abbattuti nella run, da chi gioca o dai compagni vicini, si ha un punto, per difetto; almeno 1.</param>
/// <param name="Boss">I punti del boss vinto nella run; da 0.</param>
/// <param name="ExitBonus">I punti in più per chi esce vivo dal dungeon, solo se la run ha già dato punti con piani, nemici o boss; da 0.</param>
/// <param name="DeathShare">La parte dei punti di piani, nemici e boss che resta a chi muore nella run (anche divorato dal reset), per difetto e
/// senza il bonus d'uscita (D-96, PA-37 (a)); da 0 a 1.</param>
public sealed record ClassPointsParameters(int PerFloor, int KillsPerPoint, int Boss, int ExitBonus, double DeathShare);
