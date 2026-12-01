namespace HeistLog.Application.Schema;

/// <summary>
/// POCO model of a parsed sheet template. Field names map from YAML via the
/// underscored naming convention (e.g. sheet_type → SheetType, item_fields → ItemFields).
/// `SchemaField` is a flat union: only the props relevant to its `Type` are populated.
/// </summary>
public sealed class SheetSchema
{
    public SchemaMeta Meta { get; set; } = new();
    public List<SchemaSection> Sections { get; set; } = [];
}

public sealed class SchemaMeta
{
    public string Game { get; set; } = "";
    public string SheetType { get; set; } = "";
    public string? Variant { get; set; }
    public string Version { get; set; } = "";
}

public sealed class SchemaSection
{
    public string Id { get; set; } = "";
    public string? Label { get; set; }
    public List<SchemaField> Fields { get; set; } = [];
}

public sealed class SchemaField
{
    public string Id { get; set; } = "";
    public string? Label { get; set; }
    public string Type { get; set; } = "";

    public int? Max { get; set; }
    public int? Min { get; set; }
    public int? Count { get; set; }
    public List<int>? Groups { get; set; }        // checkbox-group: box-group sizes (must sum to Count)
    public List<string>? Options { get; set; }   // radio
    public List<string>? Badges { get; set; }    // badge-set
    public string? AddLabel { get; set; }        // notes
    public object? Default { get; set; }

    // composite / nested
    public List<SchemaField>? Fields { get; set; }          // section
    public List<SchemaOption>? Choices { get; set; }        // option-list (YAML key: choices)
    public DualSide? Left { get; set; }                     // dual-track
    public DualSide? Right { get; set; }
    public int? Rows { get; set; }                          // grid
    public int? Cols { get; set; }
    public List<GridCell>? Cells { get; set; }
    public List<List<List<int>>>? Connections { get; set; } // grid: [[[r,c],[r,c]], ...]
    public XpTrack? Track { get; set; }                     // xp-section
    public List<XpPrompt>? Prompts { get; set; }
    public List<SchemaField>? ItemFields { get; set; }      // repeatable
    public List<Dictionary<string, object>>? Items { get; set; }  // repeatable defaults
    public List<TableRow>? TableRows { get; set; }          // text-table (YAML key: table_rows)
    public int? Segments { get; set; }                      // clock: 2–12
    public string? Color { get; set; }                      // clock, triangle-toggle (null = gold)
}

public sealed class SchemaOption
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string? Description { get; set; }
    public int? Count { get; set; }
}

public sealed class DualSide
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public int? Max { get; set; }
    public string Color { get; set; } = "gold";
}

public sealed class GridCell
{
    public int Row { get; set; }
    public int Col { get; set; }
    public string? Label { get; set; }
    public string? Description { get; set; }
    public bool Fixed { get; set; }
}

public sealed class XpTrack { public int Max { get; set; } }

public sealed class XpPrompt { public string Text { get; set; } = ""; public string? BlankId { get; set; } }

/// <summary>A text-table row: its own label/note/description and its own set of text cells.</summary>
public sealed class TableRow
{
    public string Id { get; set; } = "";
    public string? Label { get; set; }        // shown left of the cells
    public string? Note { get; set; }         // shown right of the cells
    public string? Description { get; set; }  // small line under the row
    public List<TableCell> Cells { get; set; } = [];
}

public sealed class TableCell
{
    public string Id { get; set; } = "";
    public string? Label { get; set; }        // caption above the cell
    public string? Placeholder { get; set; }
    public double? Width { get; set; }        // relative proportion, default 1
    public object? Default { get; set; }      // seeded text
}
