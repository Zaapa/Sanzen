using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Loading;

/// <summary>
/// Il controllo della forma di una definizione sui metadati del serializzatore, prima di leggerla:
/// <b>ogni</b> campo sconosciuto e <b>ogni</b> campo obbligatorio mancante, a ogni livello, col suo
/// percorso. Il serializzatore, con le opzioni severe di <see cref="JsonDefaults"/>, si ferma al
/// primo e nomina il campo mancante solo nel messaggio: questo controllo li nomina tutti. Un tipo polimorfo
/// (gli effetti delle abilità, T-018) ha il discriminatore come primo campo, con un valore dell'elenco; poi
/// si controllano i campi del tipo che sceglie.
/// </summary>
internal static class StrictShape
{
    public static void Check(JsonElement element, Type type, string path, Action<string, string, string> report)
    {
        var info = JsonDefaults.Strict.GetTypeInfo(type);
        switch (info.Kind)
        {
            case JsonTypeInfoKind.Object when element.ValueKind == JsonValueKind.Object && info.PolymorphismOptions is { } polymorphism:
                CheckPolymorphic(element, info, polymorphism, path, report);
                break;
            case JsonTypeInfoKind.Object when element.ValueKind == JsonValueKind.Object:
                CheckObject(element, info, path, report, discriminator: null);
                break;
            case JsonTypeInfoKind.Enumerable when element.ValueKind == JsonValueKind.Array && info.ElementType is not null:
                var index = 0;
                foreach (var item in element.EnumerateArray())
                {
                    Check(item, info.ElementType, $"{path}[{index}]", report);
                    index++;
                }

                break;
            case JsonTypeInfoKind.Dictionary when element.ValueKind == JsonValueKind.Object && info.ElementType is not null:
                foreach (var property in element.EnumerateObject())
                {
                    Check(property.Value, info.ElementType, Join(path, property.Name), report);
                }

                break;
            default:
                // Valori semplici, ID e tipi coi loro convertitori: li giudica il serializzatore.
                break;
        }
    }

    private static void CheckPolymorphic(JsonElement element, JsonTypeInfo info, JsonPolymorphismOptions polymorphism, string path, Action<string, string, string> report)
    {
        var name = polymorphism.TypeDiscriminatorPropertyName;
        var field = Join(path, name);
        if (!element.TryGetProperty(name, out var discriminator))
        {
            report(field, ContentErrorCodes.MissingField, $"{info.Type.Name}.{name}");
            return;
        }

        var known = polymorphism.DerivedTypes.Select(derived => derived.TypeDiscriminator as string).OfType<string>().ToList();
        var value = discriminator.ValueKind == JsonValueKind.String ? discriminator.GetString() : null;
        var chosen = polymorphism.DerivedTypes.FirstOrDefault(derived => value is not null && Equals(derived.TypeDiscriminator, value));
        if (chosen.DerivedType is null)
        {
            report(field, ContentErrorCodes.InvalidValue, $"{discriminator.GetRawText()} ∉ {{ {string.Join(", ", known)} }}");
            return;
        }

        if (element.EnumerateObject().First().Name != name)
        {
            report(field, ContentErrorCodes.InvalidValue, $"{name} si scrive come primo campo");
            return;
        }

        CheckObject(element, JsonDefaults.Strict.GetTypeInfo(chosen.DerivedType), path, report, name);
    }

    private static void CheckObject(JsonElement element, JsonTypeInfo info, string path, Action<string, string, string> report, string? discriminator)
    {
        var present = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (property.Name == discriminator)
            {
                continue;
            }

            present.Add(property.Name);
            var field = Join(path, property.Name);
            // Una proprietà calcolata (senza set e senza parametro del costruttore) non è un campo dei dati: il serializzatore la
            // salterebbe in silenzio, come un campo tolto (SNZ-198: `stackable` è diventato `maxStack`).
            var match = info.Properties.FirstOrDefault(candidate => candidate.Name == property.Name && (candidate.Set is not null || candidate.AssociatedParameter is not null));
            if (match is null)
            {
                report(field, ContentErrorCodes.UnknownField, $"{property.Name} ∉ {info.Type.Name}");
            }
            else if (property.Value.ValueKind != JsonValueKind.Null)
            {
                Check(property.Value, match.PropertyType, field, report);
            }
        }

        foreach (var property in info.Properties)
        {
            if (IsRequired(property) && !present.Contains(property.Name))
            {
                report(Join(path, property.Name), ContentErrorCodes.MissingField, $"{info.Type.Name}.{property.Name}");
            }
        }
    }

    private static bool IsRequired(JsonPropertyInfo property) =>
        property.IsRequired || property.AssociatedParameter is { HasDefaultValue: false };

    private static string Join(string path, string name) => path.Length == 0 ? name : $"{path}.{name}";
}
