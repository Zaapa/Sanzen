using System;
using System.Collections.Generic;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.Gameplay;

/// <summary>
/// Il testo di un corpo (SNZ-42): quale corpo, di chi, la classe (per i vestiti) e l'aspetto; dalla SNZ-43 anche il nome del morto e ciò
/// che il corpo porta, che i compagni vedono e prendono. Quando il corpo cambia, chi decide lo fa rinascere con un testo nuovo. Dalla SNZ-214
/// anche il corpo di un nemico: la specie e lo stadio, e al posto del personaggio il combattente del nemico, senza classe, aspetto e nome.
/// </summary>
public sealed record CorpseLook(Guid CorpseId, Guid CharacterId, string CharacterClass, CharacterAppearance? Appearance, string Name, IReadOnlyList<NetItem> Items,
    string? Species = null, string? Stage = null);
