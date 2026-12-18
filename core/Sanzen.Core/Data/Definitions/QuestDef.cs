using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Un annuncio della bacheca della gilda, da <c>gioco/dati/quest.json</c> (SNZ-364, docs/BACHECA_QUEST.md §5): che cosa chiede
/// (<see cref="Kind"/> e <see cref="Goal"/>), dove sta sulla bacheca (<see cref="Band"/>), quanto è difficile (<see cref="Stars"/>) e che cosa
/// dà (<see cref="Reward"/>). Il file è il catalogo da cui ogni giocatore ha i suoi annunci: la bacheca è personale (la persona, 18/12/2026,
/// D1), e quanti ne ha ognuno lo dicono i parametri <c>guild</c>. Il nome e la descrizione sono <c>quest.&lt;id&gt;.name</c> e <c>.desc</c>.
/// </summary>
/// <param name="Id">L'ID dell'annuncio.</param>
/// <param name="Kind">Che cosa chiede.</param>
/// <param name="Band">Il suo posto sulla bacheca.</param>
/// <param name="Stars">La difficoltà, da 1 a <see cref="MostStars"/>.</param>
/// <param name="Goal">Che cosa serve per finirlo, coi campi del suo tipo.</param>
/// <param name="Reward">Il premio.</param>
public sealed record QuestDef(QuestId Id, QuestKind Kind, QuestBand Band, int Stars, QuestGoalDef Goal, QuestRewardDef Reward) : IContentDef<QuestId>
{
    /// <summary>Le stelle di un annuncio, al più: ★★★★ (docs/BACHECA_QUEST.md §1.1).</summary>
    public const int MostStars = 4;

    /// <summary>
    /// Solo per la Caccia, facoltativo: i piani in cui contano le uccisioni, <c>[da, a]</c> estremi compresi; senza, ogni piano. La specie
    /// deve vivere in almeno uno di quei piani.
    /// </summary>
    public IReadOnlyList<int>? Floors { get; init; }

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (Stars is < 1 or > MostStars)
        {
            scope.Report("stars", ContentErrorCodes.OutOfRange, $"{Stars.ToString(CultureInfo.InvariantCulture)} ∉ [1, {MostStars.ToString(CultureInfo.InvariantCulture)}]");
        }

        var deepest = scope.Biomes.Select(biome => biome.Floors).DefaultIfEmpty(0).Max();
        if (Floors is not null)
        {
            if (Kind != QuestKind.Hunt)
            {
                scope.Report("floors", ContentErrorCodes.InvalidValue, "solo una caccia (kind hunt) conta in certi piani");
            }
            else if (Floors.Count != 2 || Floors[0] < 1 || Floors[1] < Floors[0] || Floors[1] > deepest)
            {
                scope.Report("floors", ContentErrorCodes.OutOfRange, $"[da, a] con 1 ≤ da ≤ a ≤ {deepest.ToString(CultureInfo.InvariantCulture)}");
            }
        }

        switch (Kind)
        {
            case QuestKind.Hunt:
                ValidateHunt(scope);
                break;
            case QuestKind.Deliver:
                ValidateDeliver(scope);
                break;
            case QuestKind.ReachFloor:
                ValidateReachFloor(scope, deepest);
                break;
            case QuestKind.DefeatBoss:
                ValidateDefeatBoss(scope);
                break;
            default:
                break;
        }

        Reward.Validate(scope, "reward");

        // SNZ-366 (D2 di SNZ-359): i punti di classe solo dalle taglie e dal boss.
        if (Reward.ClassPoints > 0 && Band != QuestBand.Bounty && Kind != QuestKind.DefeatBoss)
        {
            scope.Report("reward.classPoints", ContentErrorCodes.InvalidValue, "danno punti di classe solo le taglie (band bounty) e il boss (kind defeat_boss)");
        }
    }

    // La specie c'è e vive in qualche piano di un dungeon (dentro floors, se c'è): se no la caccia non finisce mai.
    private void ValidateHunt(ValidationScope scope)
    {
        if (RequireSpecies(scope) is { } species && !scope.Biomes.Any(biome => biome.Species.Any(entry => entry.SpeciesId == species && LivesOn(entry))))
        {
            scope.Report("goal.speciesId", ContentErrorCodes.InvalidValue, $"{species.Value} non vive in nessun piano dei dungeon{(Floors is null ? string.Empty : " fra quelli di floors")}");
        }

        RequireCount(scope);
        Forbid(scope, Goal.ItemId is not null, "goal.itemId");
        Forbid(scope, Goal.Floor != 0, "goal.floor");
    }

    private void ValidateDeliver(ValidationScope scope)
    {
        if (Goal.ItemId is { } item)
        {
            scope.RequireReference(item, "goal.itemId");
        }
        else
        {
            scope.Report("goal.itemId", ContentErrorCodes.MissingField, "una raccolta (kind deliver) dice l'oggetto");
        }

        RequireCount(scope);
        Forbid(scope, Goal.SpeciesId is not null, "goal.speciesId");
        Forbid(scope, Goal.Floor != 0, "goal.floor");
    }

    private void ValidateReachFloor(ValidationScope scope, int deepest)
    {
        if (Goal.Floor < 1 || Goal.Floor > deepest)
        {
            scope.Report("goal.floor", ContentErrorCodes.OutOfRange, $"{Goal.Floor.ToString(CultureInfo.InvariantCulture)} ∉ [1, {deepest.ToString(CultureInfo.InvariantCulture)}]");
        }

        Forbid(scope, Goal.SpeciesId is not null, "goal.speciesId");
        Forbid(scope, Goal.ItemId is not null, "goal.itemId");
        Forbid(scope, Goal.Count != 0, "goal.count");
    }

    // Il boss di un dungeon (boss in biomi.json): una specie qualunque non ha la stanza del boss.
    private void ValidateDefeatBoss(ValidationScope scope)
    {
        if (RequireSpecies(scope) is { } species && !scope.Biomes.Any(biome => biome.Boss == species))
        {
            scope.Report("goal.speciesId", ContentErrorCodes.InvalidValue, $"{species.Value} non è il boss di nessun dungeon");
        }

        Forbid(scope, Goal.ItemId is not null, "goal.itemId");
        Forbid(scope, Goal.Count != 0, "goal.count");
        Forbid(scope, Goal.Floor != 0, "goal.floor");
    }

    private bool LivesOn(BiomeSpeciesDef entry) => Floors is not { Count: 2 } || (entry.From <= Floors[1] && entry.To >= Floors[0]);

    private SpeciesId? RequireSpecies(ValidationScope scope)
    {
        if (Goal.SpeciesId is not { } species)
        {
            scope.Report("goal.speciesId", ContentErrorCodes.MissingField, $"{Kind} dice la specie");
            return null;
        }

        scope.RequireReference(species, "goal.speciesId");
        return scope.Contains(species) ? species : null;
    }

    private void RequireCount(ValidationScope scope)
    {
        if (Goal.Count < 1)
        {
            scope.Report("goal.count", ContentErrorCodes.OutOfRange, $"{Goal.Count.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)");
        }
    }

    private void Forbid(ValidationScope scope, bool written, string field)
    {
        if (written)
        {
            scope.Report(field, ContentErrorCodes.InvalidValue, $"non è un campo di {Kind}");
        }
    }
}
