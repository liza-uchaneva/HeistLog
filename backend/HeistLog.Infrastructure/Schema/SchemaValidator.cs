using HeistLog.Application.Schema;

namespace HeistLog.Infrastructure.Schema;

public static class SchemaValidator
{
    private static readonly HashSet<string> AllowedTypes =
    [
        "section", "text", "number", "checkbox", "checkbox-group", "radio", "badge-set",
        "track", "dual-track", "notes", "option-list", "grid", "xp-section", "repeatable",
        "text-table", "clock", "triangle-toggle",
        "label",  // static, non-editable text (e.g. a printed contact name); content from `items`
    ];

    private static readonly HashSet<string> AllowedColors = ["gold", "blue", "red", "green", "purple"];

    public static void Validate(SheetSchema schema)
    {
        if (string.IsNullOrWhiteSpace(schema.Meta.Game))
            throw new SchemaValidationException("meta.game is required.");
        if (string.IsNullOrWhiteSpace(schema.Meta.SheetType))
            throw new SchemaValidationException("meta.sheet_type is required.");
        if (schema.Sections.Count == 0)
            throw new SchemaValidationException("Template has no sections.");

        foreach (var section in schema.Sections)
            ValidateFields(section.Fields, depth: 0);
    }

    private static void ValidateFields(List<SchemaField> fields, int depth)
    {
        if (depth > 10)
            throw new SchemaValidationException("Section nesting too deep (possible cycle).");

        var ids = new HashSet<string>();
        foreach (var f in fields)
        {
            if (string.IsNullOrWhiteSpace(f.Id))
                throw new SchemaValidationException("Every field needs an id.");
            if (!ids.Add(f.Id))
                throw new SchemaValidationException($"Duplicate id '{f.Id}' in the same group.");
            if (!AllowedTypes.Contains(f.Type))
                throw new SchemaValidationException($"Unknown type '{f.Type}' on field '{f.Id}'.");

            ValidateField(f, depth);
        }
    }

    private static void ValidateField(SchemaField f, int depth)
    {
        switch (f.Type)
        {
            case "track":
                if (f.Max is null) throw Err(f, "track requires 'max'.");
                break;

            case "dual-track":
                if (f.Max is null) throw Err(f, "dual-track requires 'max'.");
                if (f.Left is null || string.IsNullOrWhiteSpace(f.Left.Id) || string.IsNullOrWhiteSpace(f.Left.Label))
                    throw Err(f, "dual-track requires left{id,label}.");
                if (f.Right is null || string.IsNullOrWhiteSpace(f.Right.Id) || string.IsNullOrWhiteSpace(f.Right.Label))
                    throw Err(f, "dual-track requires right{id,label}.");
                if ((f.Right.Max ?? f.Max) > f.Max)
                    throw Err(f, "dual-track right.max cannot exceed max.");
                if (!AllowedColors.Contains(f.Left.Color) || !AllowedColors.Contains(f.Right.Color))
                    throw Err(f, $"dual-track colors must be one of {string.Join(", ", AllowedColors)}.");
                break;

            case "checkbox-group":
                if (f.Count is null) throw Err(f, "checkbox-group requires 'count'.");
                if (f.Groups is not null)
                {
                    if (f.Groups.Any(g => g <= 0)) throw Err(f, "checkbox-group 'groups' sizes must be positive.");
                    if (f.Groups.Sum() != f.Count) throw Err(f, "checkbox-group 'groups' must sum to 'count'.");
                }
                break;

            case "radio":
                if (f.Options is null || f.Options.Count == 0) throw Err(f, "radio requires non-empty 'options'.");
                break;

            case "option-list":
                if (f.Choices is null || f.Choices.Count == 0) throw Err(f, "option-list requires non-empty 'choices'.");
                foreach (var c in f.Choices)
                    if (string.IsNullOrWhiteSpace(c.Id) || string.IsNullOrWhiteSpace(c.Label))
                        throw Err(f, "each option-list choice needs id and label.");
                break;

            case "badge-set":
                if (f.Badges is null || f.Badges.Count == 0) throw Err(f, "badge-set requires non-empty 'badges'.");
                break;

            case "grid":
                if (f.Rows is null || f.Cols is null) throw Err(f, "grid requires 'rows' and 'cols'.");
                foreach (var cell in f.Cells ?? [])
                    if (cell.Row < 1 || cell.Row > f.Rows || cell.Col < 1 || cell.Col > f.Cols)
                        throw Err(f, $"grid cell ({cell.Row},{cell.Col}) is out of bounds.");
                var coords = new HashSet<(int, int)>((f.Cells ?? []).Select(c => (c.Row, c.Col)));
                foreach (var conn in f.Connections ?? [])
                {
                    if (conn.Count != 2 || conn[0].Count != 2 || conn[1].Count != 2)
                        throw Err(f, "each grid connection must be [[r,c],[r,c]].");
                    foreach (var pt in conn)
                        if (!coords.Contains((pt[0], pt[1])))
                            throw Err(f, $"grid connection references undeclared cell ({pt[0]},{pt[1]}).");
                }
                break;

            case "xp-section":
                if (f.Track is null) throw Err(f, "xp-section requires 'track'.");
                if (f.Prompts is null || f.Prompts.Count == 0) throw Err(f, "xp-section requires 'prompts'.");
                foreach (var p in f.Prompts)
                    if (!string.IsNullOrWhiteSpace(p.BlankId) && !p.Text.Contains($"{{{p.BlankId}}}"))
                        throw Err(f, $"xp blank '{p.BlankId}' not found as {{{p.BlankId}}} in prompt text.");
                break;

            case "repeatable":
                if (f.ItemFields is null || f.ItemFields.Count == 0) throw Err(f, "repeatable requires 'item_fields'.");
                if (f.ItemFields.Any(x => x.Type == "text-table"))
                    throw Err(f, "text-table cannot be used inside a repeatable.");
                ValidateFields(f.ItemFields, depth + 1);
                var itemIds = new HashSet<string>(f.ItemFields.Select(x => x.Id));
                foreach (var item in f.Items ?? [])
                    foreach (var key in item.Keys)
                        if (!itemIds.Contains(key))
                            throw Err(f, $"repeatable default references unknown sub-field '{key}'.");
                break;

            case "section":
                ValidateFields(f.Fields ?? [], depth + 1);
                break;

            case "clock":
            {
                if (f.Segments is null) throw Err(f, "clock requires 'segments'.");
                if (f.Segments is < 2 or > 12) throw Err(f, "clock 'segments' must be between 2 and 12.");
                CheckColor(f);
                if (f.Default is not null)
                {
                    if (!SchemaValues.TryGetInt(f.Default, out var d) || d < 0 || d > f.Segments)
                        throw Err(f, $"clock 'default' must be a whole number from 0 to {f.Segments}.");
                }
                break;
            }

            case "triangle-toggle":
                CheckColor(f);
                break;

            case "text-table":
            {
                if (f.TableRows is null || f.TableRows.Count == 0) throw Err(f, "text-table requires non-empty 'table_rows'.");
                var rowIds = new HashSet<string>();
                foreach (var row in f.TableRows)
                {
                    // YAML `- ` / `cells:` with no value deserialize to null, overriding the initializers.
                    if (row is null || string.IsNullOrWhiteSpace(row.Id)) throw Err(f, "every table_rows entry needs an id.");
                    if (!rowIds.Add(row.Id)) throw Err(f, $"Duplicate row id '{row.Id}'.");
                    if (row.Cells is null || row.Cells.Count == 0) throw Err(f, $"row '{row.Id}' needs at least one cell.");
                    var cellIds = new HashSet<string>();
                    foreach (var cell in row.Cells)
                    {
                        if (cell is null || string.IsNullOrWhiteSpace(cell.Id)) throw Err(f, $"every cell in row '{row.Id}' needs an id.");
                        if (!cellIds.Add(cell.Id)) throw Err(f, $"Duplicate cell id '{cell.Id}' in row '{row.Id}'.");
                        if (cell.Width is <= 0) throw Err(f, $"cell '{row.Id}.{cell.Id}' width must be greater than 0.");
                    }
                }
                break;
            }
        }
    }

    private static void CheckColor(SchemaField f)
    {
        if (f.Color is not null && !AllowedColors.Contains(f.Color))
            throw Err(f, $"color must be one of {string.Join(", ", AllowedColors)}.");
    }

    private static SchemaValidationException Err(SchemaField f, string msg) =>
        new($"Field '{f.Id}': {msg}");
}
