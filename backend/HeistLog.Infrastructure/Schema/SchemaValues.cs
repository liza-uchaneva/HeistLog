using System.Globalization;
using System.Text.Json;

namespace HeistLog.Infrastructure.Schema;

/// <summary>
/// Helpers for template scalar values. YAML scalars arrive as strings ("2"), and after the
/// schema's JSON round-trip they come back as JsonElements (number or string).
/// </summary>
internal static class SchemaValues
{
    public static bool TryGetInt(object? value, out int n)
    {
        n = 0;
        switch (value)
        {
            case int i: n = i; return true;
            case long l when l is >= int.MinValue and <= int.MaxValue: n = (int)l; return true;
            case string s: return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
            case JsonElement { ValueKind: JsonValueKind.Number } je: return je.TryGetInt32(out n);
            case JsonElement { ValueKind: JsonValueKind.String } je:
                return int.TryParse(je.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
            default: return false;
        }
    }
}
