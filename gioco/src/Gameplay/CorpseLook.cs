using System;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Gameplay;

/// <summary>Il testo di un corpo (SNZ-42): quale corpo, di chi, la classe (per i vestiti) e l'aspetto.</summary>
public sealed record CorpseLook(Guid CorpseId, Guid CharacterId, string CharacterClass, CharacterAppearance? Appearance);
