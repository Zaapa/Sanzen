namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// Come si muovono e combattono i nemici, uguale per tutte le specie (<c>enemies</c> in <c>parametri.json</c>, SNZ-21). Ciò che distingue
/// una specie (vita, danno, velocità, sensi, bottino) sta nel suo stadio di <c>specie.json</c> (E-3).
/// </summary>
/// <param name="WalkShare">La parte della velocità di corsa con cui cammina (pattuglia, indagine, ritorno); fra 0 e 1.</param>
/// <param name="ArriveDistance">Entro quanti metri da un punto ci è arrivato; maggiore di 0.</param>
/// <param name="AlertSeconds">Quanto resta girato verso un rumore prima di andare a vedere; maggiore di 0.</param>
/// <param name="SearchSeconds">Quanto cerca intorno al punto dove ha perso o sentito qualcuno, prima di tornare; maggiore di 0.</param>
/// <param name="WindupSeconds">Quanto dura il gesto che prepara un attacco, prima del colpo; maggiore di 0.</param>
/// <param name="CorpseSeconds">Quanto resta a terra da morto, con l'animazione della morte, prima di sparire; maggiore di 0.</param>
/// <param name="LootSpread">Fin dove cade il bottino di ciò che si rompe (SNZ-34), in metri; 0 o più. Quello dei nemici resta nel corpo (SNZ-214).</param>
/// <param name="AttackReach">La parte della portata della sua abilità da cui attacca, un poco meno per arrivare davvero; fra 0 e 1.</param>
/// <param name="CorpseDays">Quanti giorni di gioco resta fuori dal dungeon il corpo di un nemico non frugato (SNZ-214); nel dungeon resta fino al reset. Almeno 1.</param>
/// <param name="FadeSeconds">In quanto sparisce, sfumando, il corpo di un nemico svuotato (SNZ-214); maggiore di 0.</param>
/// <param name="Awareness">L'icona sopra chi sta per notarci (SNZ-222).</param>
public sealed record EnemyParameters(double WalkShare, double ArriveDistance, double AlertSeconds, double SearchSeconds, double WindupSeconds, double CorpseSeconds, double LootSpread, double AttackReach,
    int CorpseDays, double FadeSeconds, EnemyAwarenessParameters Awareness);
