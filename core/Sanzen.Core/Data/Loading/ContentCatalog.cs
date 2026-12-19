using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Dialogue;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Data.Loading;

/// <summary>
/// L'elenco dei file di definizioni e del tipo di ciascuno (ARCHITETTURA §8.1, tutti salvo
/// <c>parametri.json</c>). Un tipo di contenuto nuovo è un record, un ID e una riga qui.
/// </summary>
public sealed class ContentCatalog
{
    public ContentCatalog(IEnumerable<ContentFile> files)
    {
        Files = files.ToList();
        var duplicate = Files.GroupBy(file => file.FileName, StringComparer.Ordinal).FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
        {
            throw new ArgumentException($"Il file {duplicate.Key} compare due volte nel catalogo.", nameof(files));
        }
    }

    public static ContentCatalog Standard { get; } = new(
    [
        new ContentFile<ItemId, ItemDef>("oggetti.json"),
        new ContentFile<ClassId, ClassDef>("classi.json"),
        new ContentFile<RaceId, RaceDef>("razze.json"),
        new ContentFile<JobId, JobDef>("job.json"),
        new ContentFile<StructureId, StructureDef>("strutture.json"),
        new ContentFile<RecipeId, RecipeDef>("ricette.json"),
        new ContentFile<MerchantId, MerchantDef>("mercanti.json"),
        new ContentFile<SpeciesId, SpeciesDef>("specie.json"),
        new ContentFile<PieceId, PieceDef>("pezzi.json"),
        new ContentFile<AbilityId, AbilityDef>("abilita.json"),
        new ContentFile<ProjectileId, ProjectileDef>("proiettili.json"),
        new ContentFile<BiomeId, BiomeDef>("biomi.json"),
        new ContentFile<WearableId, WearableDef>("vestiti.json"),
        new ContentFile<DyeId, DyeDef>("tinte.json"),
        new ContentFile<EyesId, EyesDef>("occhi.json"),
        new ContentFile<ExpressionId, ExpressionDef>("espressioni.json"),
        new ContentFile<FaceActionId, FaceActionDef>("azioni_faccia.json"),
        new ContentFile<RoomTypeId, RoomTypeDef>("tipologie_stanze.json"),
        new ContentFile<FloorLootId, FloorLootDef>("bottino_piani.json"),
        new ContentFile<GatheringId, GatheringDef>("raccolta.json"),
        new ContentFile<DialogueId, DialogueDef>("dialoghi.json"),
        new ContentFile<QuestId, QuestDef>("quest.json"),
    ]);

    public IReadOnlyList<ContentFile> Files { get; }
}
