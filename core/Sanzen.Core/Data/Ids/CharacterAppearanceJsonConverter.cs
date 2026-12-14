using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Ids;

/// <summary>
/// L'aspetto in JSON: un oggetto di dodici testi. In lettura è indulgente apposta, al contrario di tutto il resto: un aspetto
/// rovinato non deve far perdere una partita salvata né un personaggio che arriva dalla rete (SNZ-121).
/// </summary>
public sealed class CharacterAppearanceJsonConverter : JsonConverter<CharacterAppearance>
{
    private const string SkinField = "skin";
    private const string HairField = "hair";
    private const string HairDyeField = "hairDye";
    private const string TopField = "top";
    private const string TopDyeField = "topDye";
    private const string BottomField = "bottom";
    private const string BottomDyeField = "bottomDye";
    private const string ShoesField = "shoes";
    private const string ShoesDyeField = "shoesDye";
    private const string EyesField = "eyes";
    private const string EyesDyeField = "eyesDye";
    private const string BeardField = "beard";

    public override CharacterAppearance Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;
        return new CharacterAppearance(
            Dye(SkinField),
            Wearable(HairField),
            Dye(HairDyeField),
            Wearable(TopField),
            Dye(TopDyeField),
            Wearable(BottomField),
            Dye(BottomDyeField),
            Wearable(ShoesField),
            Dye(ShoesDyeField),
            Text(EyesField) is { } eyes ? new EyesId(eyes) : default,
            Dye(EyesDyeField),
            Wearable(BeardField));

        DyeId Dye(string field) => Text(field) is { } text ? new DyeId(text) : default;

        WearableId Wearable(string field) => Text(field) is { } text ? new WearableId(text) : default;

        string? Text(string field) =>
            root.ValueKind == JsonValueKind.Object && root.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.String
                ? ReadText(value)
                : null;

        // Un testo Unicode spezzato non si legge: il campo non vale, come uno che non c'è.
        static string? ReadText(JsonElement value)
        {
            try
            {
                return value.GetString();
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }
    }

    public override void Write(Utf8JsonWriter writer, CharacterAppearance value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(value);
        writer.WriteStartObject();
        writer.WriteString(SkinField, value.Skin.Value);
        writer.WriteString(HairField, value.Hair.Value);
        writer.WriteString(HairDyeField, value.HairDye.Value);
        writer.WriteString(TopField, value.Top.Value);
        writer.WriteString(TopDyeField, value.TopDye.Value);
        writer.WriteString(BottomField, value.Bottom.Value);
        writer.WriteString(BottomDyeField, value.BottomDye.Value);
        writer.WriteString(ShoesField, value.Shoes.Value);
        writer.WriteString(ShoesDyeField, value.ShoesDye.Value);
        writer.WriteString(EyesField, value.Eyes.Value);
        writer.WriteString(EyesDyeField, value.EyesDye.Value);
        writer.WriteString(BeardField, value.Beard.Value);
        writer.WriteEndObject();
    }
}
