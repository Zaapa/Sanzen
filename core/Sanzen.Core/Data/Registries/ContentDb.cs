using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Dialogue;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Data.Registries;

/// <summary>
/// I contenuti del gioco letti all'avvio (ARCHITETTURA §11.2): un <see cref="Registry{TId, TDef}"/> per
/// tipo, i parametri globali (<see cref="GameParameters"/>, T-002), l'impronta dei dati (<see cref="ContentHash"/>, §11.5) e i nomi di aspetto citati dalle
/// definizioni. Si passa esplicitamente a chi lo usa; non cambia dopo l'avvio.
/// </summary>
public sealed class ContentDb
{
    private readonly Dictionary<Type, IRegistry> _byDefinition;
    private readonly Dictionary<Type, IRegistry> _byId;
    private readonly GameParameters? _parameters;

    internal ContentDb(IEnumerable<IRegistry> registries, GameParameters? parameters, string contentHash, IReadOnlyList<VisualReference> visualReferences,
        PlayerDifficulty? difficulty = null)
    {
        _parameters = parameters;
        Difficulty = difficulty ?? PlayerDifficulty.Neutral;
        var list = registries.ToList();
        _byDefinition = list.ToDictionary(registry => registry.DefinitionType);
        _byId = list.ToDictionary(registry => registry.IdType);
        ContentHash = contentHash;
        VisualReferences = visualReferences;
    }

    /// <summary>Nessun registro: per le simulazioni di prova che non leggono contenuti.</summary>
    public static ContentDb Empty { get; } = new([], null, string.Empty, []);

    /// <summary>SHA-256, in esadecimale minuscolo, di <c>parametri.json</c> e dei file di definizioni.</summary>
    public string ContentHash { get; }

    /// <summary>Ogni <c>visual</c> e <c>vfx</c> citato nelle definizioni: lo controlla un test col motore.</summary>
    public IReadOnlyList<VisualReference> VisualReferences { get; }

    /// <summary>La difficoltà secondo il numero di giocatori (SNZ-22, <c>difficolta_giocatori.json</c>); senza il file, nessun adattamento.</summary>
    public PlayerDifficulty Difficulty { get; }

    /// <summary>Se ha i numeri globali: <see cref="Empty"/> no.</summary>
    public bool HasParameters => _parameters is not null;

    /// <summary>I numeri globali di <c>parametri.json</c> (T-002); <see cref="Empty"/> non li ha, e chiederli lì è un difetto.</summary>
    public GameParameters Parameters => _parameters
        ?? throw new InvalidOperationException("Questi contenuti non hanno i parametri globali (parametri.json).");

    public Registry<ItemId, ItemDef> Items => Registry<ItemId, ItemDef>();

    public Registry<RaceId, RaceDef> Races => Registry<RaceId, RaceDef>();

    public Registry<ClassId, ClassDef> Classes => Registry<ClassId, ClassDef>();

    public Registry<JobId, JobDef> Jobs => Registry<JobId, JobDef>();

    public Registry<StructureId, StructureDef> Structures => Registry<StructureId, StructureDef>();

    public Registry<RecipeId, RecipeDef> Recipes => Registry<RecipeId, RecipeDef>();

    public Registry<MerchantId, MerchantDef> Merchants => Registry<MerchantId, MerchantDef>();

    public Registry<SpeciesId, SpeciesDef> Species => Registry<SpeciesId, SpeciesDef>();

    public Registry<PieceId, PieceDef> Pieces => Registry<PieceId, PieceDef>();

    public Registry<AbilityId, AbilityDef> Abilities => Registry<AbilityId, AbilityDef>();

    public Registry<ProjectileId, ProjectileDef> Projectiles => Registry<ProjectileId, ProjectileDef>();

    public Registry<BiomeId, BiomeDef> Biomes => Registry<BiomeId, BiomeDef>();

    public Registry<WearableId, WearableDef> Wearables => Registry<WearableId, WearableDef>();

    public Registry<DyeId, DyeDef> Dyes => Registry<DyeId, DyeDef>();

    public Registry<EyesId, EyesDef> Eyes => Registry<EyesId, EyesDef>();

    public Registry<ExpressionId, ExpressionDef> Expressions => Registry<ExpressionId, ExpressionDef>();

    public Registry<FaceActionId, FaceActionDef> FaceActions => Registry<FaceActionId, FaceActionDef>();

    /// <summary>Le tipologie delle stanze del dungeon (SNZ-168): le misure che il controllo dei <c>.livello</c> pretende.</summary>
    public Registry<RoomTypeId, RoomTypeDef> RoomTypes => Registry<RoomTypeId, RoomTypeDef>();

    /// <summary>Il bottino dei piani del dungeon (SNZ-227): le tabelle delle stanze e del premio per piano.</summary>
    public Registry<FloorLootId, FloorLootDef> FloorLoot => Registry<FloorLootId, FloorLootDef>();

    /// <summary>I nodi di risorse e gli oggetti distruttibili dei luoghi (SNZ-34).</summary>
    public Registry<GatheringId, GatheringDef> Gatherings => Registry<GatheringId, GatheringDef>();

    /// <summary>I dialoghi degli NPC (SNZ-308), uno per NPC che parla.</summary>
    public Registry<DialogueId, DialogueDef> Dialogues => Registry<DialogueId, DialogueDef>();

    /// <summary>Gli annunci della bacheca della gilda (SNZ-364), il catalogo da cui ogni giocatore ha i suoi.</summary>
    public Registry<QuestId, QuestDef> Quests => Registry<QuestId, QuestDef>();

    /// <summary>Il registro delle definizioni <typeparamref name="TDef"/>; un tipo che il catalogo non ha è un difetto.</summary>
    public Registry<TId, TDef> Registry<TId, TDef>()
        where TId : struct, IContentId<TId>
        where TDef : IContentDef<TId> =>
        _byDefinition.TryGetValue(typeof(TDef), out var registry)
            ? (Registry<TId, TDef>)registry
            : throw new KeyNotFoundException($"Nessun registro di {typeof(TDef).Name} nel catalogo dei contenuti.");

    /// <summary>Se il catalogo ha il registro delle definizioni <typeparamref name="TDef"/> (SNZ-366: i cataloghi di prova ne hanno solo alcuni).</summary>
    internal bool HasRegistry<TDef>() => _byDefinition.ContainsKey(typeof(TDef));

    internal bool Contains<TId>(TId id)
        where TId : struct, IContentId<TId> =>
        id.Value is not null && RegistryOf<TId>().Contains(id.Value);

    internal string FileOf<TId>()
        where TId : struct, IContentId<TId> => RegistryOf<TId>().FileName;

    private IRegistry RegistryOf<TId>() =>
        _byId.TryGetValue(typeof(TId), out var registry)
            ? registry
            : throw new InvalidOperationException($"Nessun registro per gli ID {typeof(TId).Name} nel catalogo dei contenuti.");
}
