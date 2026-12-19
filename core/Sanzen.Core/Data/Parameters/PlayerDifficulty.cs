namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// La difficoltà secondo il numero di giocatori (SNZ-22, RF-07), da <c>gioco/dati/difficolta_giocatori.json</c>: quanto crescono la vita e il
/// numero dei nemici che compaiono per ogni numero di giocatori collegati (<see cref="PerPlayers"/>), e quanti nemici fa nascere un punto
/// <c>nemico</c> nelle fasce di piani del dungeon (<see cref="Density"/>). Le regole che lo usano sono in
/// <c>Rules.Dungeon.PlayerScaling</c>. Entra nell'impronta dei dati: la probabilità dei punti cambia la composizione dei piani,
/// che ogni PC fa da sé.
/// </summary>
/// <param name="PerPlayers">Una riga per numero di giocatori, da 1 senza buchi: oltre l'ultima vale l'ultima.</param>
/// <param name="Density">Le fasce di piani, senza sovrapposizioni; un piano fuori dalle fasce ha un nemico per punto e la probabilità di <c>parametri.json</c>.</param>
/// <param name="SpreadMeters">Di quanti metri stanno lontani fra loro i nemici nati dallo stesso punto, intorno al punto.</param>
public sealed record PlayerDifficulty(IReadOnlyList<PlayerRow> PerPlayers, IReadOnlyList<DensityBand> Density, double SpreadMeters)
{
    /// <summary>Il nome del file in <c>gioco/dati</c>.</summary>
    public const string FileName = "difficolta_giocatori.json";

    /// <summary>
    /// Il tetto dei due moltiplicatori di una riga: dieci volte la vita o il numero di un giocatore solo è già oltre ogni bilanciamento
    /// sensato, e tiene i conti lontani dall'infinito e dalla saturazione degli interi.
    /// </summary>
    public const double MostMultiplier = 10;

    /// <summary>Il tetto di <c>enemiesPerPoint</c>: più di 20 nemici in cerchio attorno a un punto non stanno in una stanza.</summary>
    public const int MostEnemiesPerPoint = 20;

    /// <summary>Il tetto di <c>spreadMeters</c>: oltre 10 m i nemici di un punto escono dalla stanza.</summary>
    public const double MostSpreadMeters = 10;

    /// <summary>Nessun adattamento: una riga sola, a 1, e nessuna fascia. È ciò che vale senza il file (le prove che non lo scrivono).</summary>
    public static PlayerDifficulty Neutral { get; } = new([new PlayerRow(1, 1, 1)], [], 0);
}

/// <summary>Una riga della tabella dei giocatori.</summary>
/// <param name="Players">Quanti giocatori collegati.</param>
/// <param name="HealthMultiplier">Per quanto si moltiplica la vita massima della specie, alla nascita del nemico.</param>
/// <param name="EnemyCountMultiplier">Per quanto si moltiplica il numero di nemici che fa nascere un punto.</param>
public sealed record PlayerRow(int Players, double HealthMultiplier, double EnemyCountMultiplier);

/// <summary>Una fascia di piani del dungeon.</summary>
/// <param name="Floors">I piani, <c>[da, a]</c> estremi compresi.</param>
/// <param name="EnemiesPerPoint">Quanti nemici fa nascere un punto <c>nemico</c> pieno, con un giocatore: <c>[min, max]</c>, estremi compresi.</param>
/// <param name="EnemyChance">La probabilità che un punto <c>nemico</c> sia pieno: sostituisce <c>dungeon.floor.enemyChance</c> nella fascia.</param>
public sealed record DensityBand(IReadOnlyList<int> Floors, IReadOnlyList<int> EnemiesPerPoint, double EnemyChance)
{
    /// <summary>Il primo piano della fascia.</summary>
    public int From => Floors.Count > 0 ? Floors[0] : 0;

    /// <summary>L'ultimo.</summary>
    public int To => Floors.Count > 1 ? Floors[1] : From;

    /// <summary>Il minimo di nemici per punto.</summary>
    public int Fewest => EnemiesPerPoint.Count > 0 ? EnemiesPerPoint[0] : 1;

    /// <summary>Il massimo.</summary>
    public int Most => EnemiesPerPoint.Count > 1 ? EnemiesPerPoint[1] : Fewest;

    /// <summary>Se il piano sta nella fascia.</summary>
    public bool IsOn(int floor) => floor >= From && floor <= To;
}
