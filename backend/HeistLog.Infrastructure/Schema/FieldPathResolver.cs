using System.Text.Json;
using System.Text.RegularExpressions;
using HeistLog.Application.Schema;

namespace HeistLog.Infrastructure.Schema;

/// <summary>
/// Resolves a dot/index fieldPath against a schema and validates a value.
/// Sections are transparent (they don't appear in paths). Composite fields add
/// a leaf segment: dual-track .{sideId}, grid .r{n}c{n}, badge-set .{badgeId},
/// option-list .{optionId}, xp-section .track | .{blankId}, notes .{anyId},
/// text-table .{rowId}.{cellId}, triangle-toggle .up|.down, repeatable [i].{subId}…  A null value (delete) is accepted on any valid leaf.
/// </summary>
public sealed class FieldPathResolver : IFieldPathResolver
{
    public string? Validate(SheetSchema schema, string fieldPath, JsonElement? value)
    {
        var segs = ParsePath(fieldPath);
        if (segs.Count == 0) return "Empty field path.";

        var roots = new List<SchemaField>();
        foreach (var s in schema.Sections) CollectAddressable(s.Fields, roots);

        var field = roots.FirstOrDefault(f => f.Id == segs[0].Id);
        if (field is null) return $"Unknown field '{segs[0].Id}'.";

        return Resolve(field, segs, 0, value);
    }

    private static void CollectAddressable(List<SchemaField> fields, List<SchemaField> acc)
    {
        foreach (var f in fields)
        {
            if (f.Type == "section") CollectAddressable(f.Fields ?? [], acc);
            else acc.Add(f);
        }
    }

    private string? Resolve(SchemaField f, List<Seg> segs, int i, JsonElement? value)
    {
        bool isLast = i == segs.Count - 1;

        switch (f.Type)
        {
            case "text": return isLast ? ExpectString(value, f.Id) : TooDeep(f.Id);
            case "number": return isLast ? ExpectInt(value, f.Min, f.Max, f.Id) : TooDeep(f.Id);
            case "checkbox": return isLast ? ExpectBool(value, f.Id) : TooDeep(f.Id);
            case "checkbox-group": return isLast ? ExpectInt(value, 0, f.Count!.Value, f.Id) : TooDeep(f.Id);
            case "radio": return isLast ? ExpectEnum(value, f.Options!, f.Id) : TooDeep(f.Id);
            case "track": return isLast ? ExpectInt(value, 0, f.Max!.Value, f.Id) : TooDeep(f.Id);
            case "clock": return isLast ? ExpectInt(value, 0, f.Segments!.Value, f.Id) : TooDeep(f.Id);

            case "triangle-toggle":
            {
                if (i + 1 != segs.Count - 1) return $"triangle-toggle '{f.Id}' needs .up or .down.";
                var side = segs[i + 1].Id;
                if (side is not ("up" or "down")) return $"Unknown segment '{side}' on triangle-toggle '{f.Id}' (use .up or .down).";
                return ExpectBool(value, side);
            }

            case "dual-track":
            {
                if (isLast) return $"dual-track '{f.Id}' needs a side segment (.{f.Left!.Id} or .{f.Right!.Id}).";
                var side = segs[i + 1].Id;
                if (i + 1 != segs.Count - 1) return TooDeep(f.Id);
                if (side == f.Left!.Id) return ExpectInt(value, 0, f.Max!.Value, side);
                if (side == f.Right!.Id) return ExpectInt(value, 0, f.Right.Max ?? f.Max!.Value, side);
                return $"Unknown side '{side}' on dual-track '{f.Id}'.";
            }

            case "badge-set":
            {
                if (isLast) return $"badge-set '{f.Id}' needs a badge segment.";
                if (i + 1 != segs.Count - 1) return TooDeep(f.Id);
                var badge = segs[i + 1].Id;
                if (!f.Badges!.Any(b => Slug(b) == badge)) return $"Unknown badge '{badge}' on '{f.Id}'.";
                return ExpectBool(value, badge);
            }

            case "option-list":
            {
                if (isLast) return $"option-list '{f.Id}' needs an option segment.";
                if (i + 1 != segs.Count - 1) return TooDeep(f.Id);
                var optId = segs[i + 1].Id;
                var opt = f.Choices!.FirstOrDefault(c => c.Id == optId);
                if (opt is null) return $"Unknown option '{optId}' on '{f.Id}'.";
                return opt.Count is int c ? ExpectInt(value, 0, c, optId) : ExpectBool(value, optId);
            }

            case "grid":
            {
                if (isLast) return $"grid '{f.Id}' needs a cell segment (r#c#).";
                if (i + 1 != segs.Count - 1) return TooDeep(f.Id);
                var m = Regex.Match(segs[i + 1].Id, @"^r(\d+)c(\d+)$");
                if (!m.Success) return $"grid cell segment must look like r#c# on '{f.Id}'.";
                int row = int.Parse(m.Groups[1].Value), col = int.Parse(m.Groups[2].Value);
                var cell = (f.Cells ?? []).FirstOrDefault(x => x.Row == row && x.Col == col);
                if (cell is null) return $"grid cell ({row},{col}) is not declared on '{f.Id}'.";
                if (cell.Fixed) return $"grid cell ({row},{col}) is fixed and not editable.";
                return ExpectBool(value, $"r{row}c{col}");
            }

            case "xp-section":
            {
                if (isLast) return $"xp-section '{f.Id}' needs .track or a blank segment.";
                if (i + 1 != segs.Count - 1) return TooDeep(f.Id);
                var leaf = segs[i + 1].Id;
                if (leaf == "track") return ExpectInt(value, 0, f.Track!.Max, leaf);
                if ((f.Prompts ?? []).Any(p => p.BlankId == leaf)) return ExpectString(value, leaf);
                return $"Unknown xp leaf '{leaf}' on '{f.Id}'.";
            }

            case "notes":
            {
                // dynamic: any single child id, string value (null = delete)
                if (isLast) return $"notes '{f.Id}' needs an entry id segment.";
                if (i + 1 != segs.Count - 1) return TooDeep(f.Id);
                return ExpectString(value, segs[i + 1].Id);
            }

            case "text-table":
            {
                if (i + 2 != segs.Count - 1) return $"text-table '{f.Id}' needs .{{rowId}}.{{cellId}}.";
                var row = (f.TableRows ?? []).FirstOrDefault(r => r.Id == segs[i + 1].Id);
                if (row is null) return $"Unknown row '{segs[i + 1].Id}' on text-table '{f.Id}'.";
                var cellId = segs[i + 2].Id;
                if (row.Cells.All(c => c.Id != cellId)) return $"Unknown cell '{cellId}' in row '{row.Id}' on '{f.Id}'.";
                return ExpectString(value, cellId);
            }

            case "repeatable":
            {
                if (segs[i].Index is not int idx) return $"repeatable '{f.Id}' needs an [index].";
                if (f.Count is int count && (idx < 0 || idx >= count))
                    return $"index {idx} out of range for repeatable '{f.Id}' (0..{count - 1}).";
                if (isLast) return $"repeatable '{f.Id}' needs a sub-field segment.";
                var subId = segs[i + 1].Id;
                var sub = (f.ItemFields ?? []).FirstOrDefault(x => x.Id == subId);
                if (sub is null) return $"Unknown sub-field '{subId}' on repeatable '{f.Id}'.";
                return Resolve(sub, segs, i + 1, value);
            }

            default:
                return $"Field '{f.Id}' of type '{f.Type}' is not addressable.";
        }
    }

    // ---- value checks (null = delete, always allowed) ----

    private static string? ExpectString(JsonElement? v, string id) =>
        v is null || v.Value.ValueKind == JsonValueKind.String ? null : $"'{id}' expects a string.";

    private static string? ExpectBool(JsonElement? v, string id) =>
        v is null || v.Value.ValueKind is JsonValueKind.True or JsonValueKind.False ? null : $"'{id}' expects a boolean.";

    private static string? ExpectInt(JsonElement? v, int? min, int? max, string id)
    {
        if (v is null) return null;
        if (v.Value.ValueKind != JsonValueKind.Number || !v.Value.TryGetInt32(out var n))
            return $"'{id}' expects an integer.";
        if (min is int lo && n < lo) return $"value {n} below minimum {lo} for '{id}'.";
        if (max is int hi && n > hi) return $"value {n} above maximum {hi} for '{id}'.";
        return null;
    }

    private static string? ExpectEnum(JsonElement? v, List<string> options, string id)
    {
        if (v is null) return null;
        if (v.Value.ValueKind != JsonValueKind.String) return $"'{id}' expects a string.";
        var s = v.Value.GetString();
        return options.Contains(s!) ? null : $"value '{s}' is not one of {string.Join(", ", options)} for '{id}'.";
    }

    private static string TooDeep(string id) => $"field path goes too deep at '{id}'.";

    public static string Slug(string s) => s.Trim().ToLowerInvariant().Replace(' ', '_');

    private readonly record struct Seg(string Id, int? Index);

    private static List<Seg> ParsePath(string path)
    {
        var result = new List<Seg>();
        if (string.IsNullOrWhiteSpace(path)) return result;
        foreach (var raw in path.Split('.'))
        {
            var m = Regex.Match(raw, @"^([^\[\]]+)(?:\[(\d+)\])?$");
            if (!m.Success) { result.Add(new Seg(raw, null)); continue; }
            int? idx = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : null;
            result.Add(new Seg(m.Groups[1].Value, idx));
        }
        return result;
    }
}
