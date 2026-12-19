using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>Uno stadio di una specie (SNZ-21): com'è, come combatte, che cosa lascia e come pensa.</summary>
/// <param name="Id">L'ID, unico nella specie.</param>
/// <param name="Visual">La scena <c>res://scenes/visual/&lt;visual&gt;.tscn</c>, con le animazioni <c>idle</c>, <c>walk</c>, <c>attack</c> e <c>death</c>.</param>
/// <param name="Brain">Il cervello (<c>IEnemyBrain</c>) registrato con questo nome in <c>SimulationBuilder</c>.</param>
/// <param name="BaseStats">Le statistiche di base.</param>
/// <param name="Senses">Che cosa vede e che cosa sente.</param>
public sealed record StageDef(StageId Id, string Visual, string Brain, StageStats BaseStats, EnemySenses Senses)
{
    /// <summary>I punti evolutivi da cui la specie arriva qui (T-045); <c>null</c> nel primo stadio.</summary>
    public int? EvolveAt { get; init; }

    /// <summary>Le abilità, da <c>abilita.json</c>: la prima è il suo attacco.</summary>
    public IReadOnlyList<AbilityId> Abilities { get; init; } = [];

    /// <summary>Il bottino: ogni voce cade per conto suo, con la sua probabilità.</summary>
    public IReadOnlyList<LootDef> Loot { get; init; } = [];

    /// <summary>
    /// Il bottino scelto (SNZ-392, <c>lootPick</c>): oltre a <see cref="Loot"/> cade sempre una sola di queste voci, scelta a caso col suo peso
    /// (<c>itemId</c>, <c>count</c>, <c>weight</c>, come il bottino dei temi in <c>biomi.json</c>). Vuoto, niente: il pezzo unico di un boss.
    /// </summary>
    public IReadOnlyList<BiomeLootDef> LootPick { get; init; } = [];

    /// <summary>La misura del corpo (SNZ-175); <c>null</c> vale quella della scena del nemico.</summary>
    public EnemyBody? Body { get; init; }

    /// <summary>Come combatte (SNZ-223): schivate e riposizionamento; <c>null</c> combatte da fermo, come prima.</summary>
    public EnemyTactics? Tactics { get; init; }

    /// <summary>Il rango (SNZ-298): un boss prende gli stati a modo suo (<see cref="StageRank.Boss"/>); <see cref="StageRank.Normal"/> se manca.</summary>
    public StageRank Rank { get; init; }

    /// <summary>Quanto resiste agli stati (SNZ-298); <c>null</c> non resiste a niente.</summary>
    public StatusResistDef? StatusResist { get; init; }

    /// <summary>Come combatte un boss (SNZ-40): le sue mosse; <c>null</c> per un nemico che attacca con la prima abilità, come gli altri.</summary>
    public BossDef? Boss { get; init; }

    internal void Validate(ValidationScope scope, string field)
    {
        if (string.IsNullOrEmpty(Visual))
        {
            scope.Report($"{field}.visual", ContentErrorCodes.InvalidValue, "\"\"");
        }

        if (string.IsNullOrEmpty(Brain))
        {
            scope.Report($"{field}.brain", ContentErrorCodes.InvalidValue, "\"\"");
        }

        if (Abilities.Count == 0)
        {
            scope.Report($"{field}.abilities", ContentErrorCodes.InvalidValue, "[] : serve almeno l'attacco");
        }

        for (var index = 0; index < Abilities.Count; index++)
        {
            scope.RequireReference(Abilities[index], $"{field}.abilities[{index.ToString(CultureInfo.InvariantCulture)}]");
        }

        BaseStats.Validate(scope, $"{field}.baseStats");
        Senses.Validate(scope, $"{field}.senses");
        Body?.Validate(scope, $"{field}.body");
        Tactics?.Validate(scope, $"{field}.tactics");
        StatusResist?.Validate(scope, $"{field}.statusResist");
        Boss?.Validate(scope, $"{field}.boss");
        for (var index = 0; index < Loot.Count; index++)
        {
            Loot[index].Validate(scope, $"{field}.loot[{index.ToString(CultureInfo.InvariantCulture)}]");
        }

        for (var index = 0; index < LootPick.Count; index++)
        {
            var at = $"{field}.lootPick[{index.ToString(CultureInfo.InvariantCulture)}]";
            if (LootPick[index] is not { } pick)
            {
                scope.Report(at, ContentErrorCodes.InvalidValue, "null non è una voce");
                continue;
            }

            scope.RequireReference(pick.ItemId, $"{at}.itemId");
            if (pick.Count < 1 || pick.Weight < 1)
            {
                scope.Report(pick.Count < 1 ? $"{at}.count" : $"{at}.weight", ContentErrorCodes.OutOfRange, $"{(pick.Count < 1 ? pick.Count : pick.Weight).ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)");
            }
        }
    }
}
