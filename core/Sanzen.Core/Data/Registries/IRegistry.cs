namespace Sanzen.Core.Data.Registries;

/// <summary>Ciò che il caricamento e la validazione sanno di un registro, senza i suoi tipi.</summary>
internal interface IRegistry
{
    string FileName { get; }

    Type IdType { get; }

    Type DefinitionType { get; }

    bool Contains(string id);
}
