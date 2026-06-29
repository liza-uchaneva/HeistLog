using System.Text.Json;
using System.Text.Json.Serialization;
using HeistLog.Application.Schema;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace HeistLog.Infrastructure.Schema;

public sealed class SchemaParser : ISchemaParser
{
    private static readonly IDeserializer Yaml = new DeserializerBuilder()
        .WithNamingConvention(UnderscoredNamingConvention.Instance) // sheet_type → SheetType
        .IgnoreUnmatchedProperties()
        .Build();

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public SheetSchema Parse(string yaml)
    {
        SheetSchema schema;
        try
        {
            schema = Yaml.Deserialize<SheetSchema>(yaml)
                ?? throw new SchemaValidationException("Template is empty.");
        }
        catch (SchemaValidationException) { throw; }
        catch (Exception ex)
        {
            throw new SchemaValidationException($"YAML parse error: {ex.Message}");
        }

        SchemaValidator.Validate(schema);
        return schema;
    }

    public string ToJson(SheetSchema schema) => JsonSerializer.Serialize(schema, Json);

    public SheetSchema FromJson(string json) =>
        JsonSerializer.Deserialize<SheetSchema>(json, Json) ?? new SheetSchema();
}
