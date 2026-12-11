using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Tests.Support;

/// <summary>Oggetto di prova: un campo obbligatorio (<c>id</c>) e uno facoltativo col suo default.</summary>
public sealed record TestItemDef(ItemId Id, int Value = 7) : IContentDef<ItemId>;
