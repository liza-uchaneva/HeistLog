namespace HeistLog.Application.Schema;

public interface ISchemaParser
{
    /// <summary>Parse YAML into a validated SheetSchema. Throws SchemaValidationException on bad input.</summary>
    SheetSchema Parse(string yaml);

    /// <summary>Serialize a schema to canonical (camelCase) JSON for storage.</summary>
    string ToJson(SheetSchema schema);

    /// <summary>Rehydrate a schema from stored JSON.</summary>
    SheetSchema FromJson(string json);
}

public interface IFieldPathResolver
{
    /// <summary>
    /// Returns null if (fieldPath, value) is valid for this schema; otherwise a human-readable error.
    /// `value` is a JSON scalar (bool/number/string) or null (delete).
    /// </summary>
    string? Validate(SheetSchema schema, string fieldPath, System.Text.Json.JsonElement? value);
}
