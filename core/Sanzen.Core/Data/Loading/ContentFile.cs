using Sanzen.Core.Data.Registries;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Loading;

/// <summary>
/// Un file di definizioni del catalogo: il nome in <c>gioco/dati/</c> e il tipo delle sue definizioni
/// (<see cref="ContentFile{TId, TDef}"/>).
/// </summary>
public abstract class ContentFile
{
    private protected ContentFile(string fileName)
    {
        FileName = fileName;
    }

    public string FileName { get; }

    internal abstract IRegistry Read(string text, List<ContentError> errors, List<VisualReference> visuals);

    internal abstract IRegistry Empty();

    internal abstract void Validate(ContentDb content, List<ContentError> errors);
}
