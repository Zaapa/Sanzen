namespace Sanzen.Core.Common;

/// <summary>
/// Base degli ID tipizzati dei contenuti (ARCHITETTURA §11.2): ogni tipo di contenuto ha il suo
/// <c>readonly record struct</c>, così il compilatore impedisce di passare un oggetto dove serve una
/// specie. In JSON l'ID è testo (<see cref="ContentIdJsonConverter{TId}"/>).
/// </summary>
public interface IContentId<TSelf>
    where TSelf : struct, IContentId<TSelf>
{
    string Value { get; }

    static abstract TSelf FromValue(string value);
}
