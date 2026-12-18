using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Tests.Support;

/// <summary>Annuncio di prova della bacheca (SNZ-366), solo con l'ID: al salvataggio basta sapere quali annunci ci sono.</summary>
public sealed record TestQuestDef(QuestId Id) : IContentDef<QuestId>;
