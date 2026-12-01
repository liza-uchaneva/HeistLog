using FluentAssertions;
using HeistLog.Application.Schema;
using HeistLog.Infrastructure.Schema;
using Xunit;

namespace HeistLog.Tests.Sheets;

public class SchemaValidatorTests
{
    private readonly ISchemaParser _parser = new SchemaParser();
    private void Parse(string yaml) => _parser.Parse(yaml);

    [Fact]
    public void Rejects_UnknownType()
    {
        var act = () => Parse("""
            meta: { game: g, sheet_type: crew, version: "1" }
            sections: [ { id: s, fields: [ { id: x, type: bogus } ] } ]
            """);
        act.Should().Throw<SchemaValidationException>().WithMessage("*bogus*");
    }

    [Fact]
    public void Rejects_TrackWithoutMax()
    {
        var act = () => Parse("""
            meta: { game: g, sheet_type: crew, version: "1" }
            sections: [ { id: s, fields: [ { id: meter, type: track } ] } ]
            """);
        act.Should().Throw<SchemaValidationException>().WithMessage("*max*");
    }

    [Fact]
    public void Rejects_DuplicateIdsInSection()
    {
        var act = () => Parse("""
            meta: { game: g, sheet_type: crew, version: "1" }
            sections: [ { id: s, fields: [ { id: a, type: text }, { id: a, type: text } ] } ]
            """);
        act.Should().Throw<SchemaValidationException>().WithMessage("*Duplicate*a*");
    }

    [Fact]
    public void Rejects_CheckboxGroupWhereGroupsDoNotSumToCount()
    {
        var act = () => Parse("""
            meta: { game: g, sheet_type: crew, version: "1" }
            sections: [ { id: s, fields: [ { id: v, type: checkbox-group, count: 12, groups: [4, 7] } ] } ]
            """);
        act.Should().Throw<SchemaValidationException>().WithMessage("*groups*");
    }

    [Fact]
    public void Rejects_RadioWithoutOptions()
    {
        var act = () => Parse("""
            meta: { game: g, sheet_type: crew, version: "1" }
            sections: [ { id: s, fields: [ { id: state, type: radio } ] } ]
            """);
        act.Should().Throw<SchemaValidationException>().WithMessage("*options*");
    }

    [Fact]
    public void Rejects_OptionListWithoutChoices()
    {
        var act = () => Parse("""
            meta: { game: g, sheet_type: crew, version: "1" }
            sections: [ { id: s, fields: [ { id: a, type: option-list } ] } ]
            """);
        act.Should().Throw<SchemaValidationException>().WithMessage("*choices*");
    }

    [Fact]
    public void Rejects_XpBlankNotInPromptText()
    {
        var act = () => Parse("""
            meta: { game: g, sheet_type: crew, version: "1" }
            sections:
              - id: s
                fields:
                  - id: xp
                    type: xp-section
                    track: { max: 8 }
                    prompts:
                      - { text: "do a thing", blank_id: missing }
            """);
        act.Should().Throw<SchemaValidationException>().WithMessage("*missing*{missing}*");
    }

    [Fact]
    public void Rejects_GridConnectionToUndeclaredCell()
    {
        var act = () => Parse("""
            meta: { game: g, sheet_type: crew, version: "1" }
            sections:
              - id: s
                fields:
                  - id: grid1
                    type: grid
                    rows: 2
                    cols: 2
                    cells: [ { row: 1, col: 1 } ]
                    connections: [ [ [1,1], [2,2] ] ]
            """);
        act.Should().Throw<SchemaValidationException>().WithMessage("*undeclared*");
    }

    [Fact]
    public void Accepts_FullValidTemplate()
    {
        var act = () => Parse(ValidTemplates.FullCrew);
        act.Should().NotThrow();
    }

    [Fact]
    public void Accepts_LabelSubFieldInRepeatable()
    {
        var act = () => Parse("""
            meta: { game: g, sheet_type: reference, version: "1" }
            sections:
              - id: c
                fields:
                  - id: contacts
                    type: repeatable
                    count: 2
                    item_fields:
                      - { id: marked, type: checkbox }
                      - { id: name, type: label }
                      - { id: note, type: text }
                    items:
                      - { name: "Gagan, an academic" }
            """);
        act.Should().NotThrow();
    }

    // ---- text-table ----

    private const string Head = "meta: { game: g, sheet_type: character, version: \"1\" }\n";

    internal const string HarmYaml = """
        meta: { game: g, sheet_type: character, version: "1" }
        sections:
          - id: s
            fields:
              - id: harm
                label: HARM
                type: text-table
                table_rows:
                  - id: severe
                    label: "3"
                    note: "Need help"
                    cells:
                      - { id: a, placeholder: "Severe harm" }
                  - id: moderate
                    label: "2"
                    note: "-1d"
                    cells:
                      - { id: a }
                  - id: lesser
                    label: "1"
                    note: "Less effect"
                    cells:
                      - { id: a }
                      - { id: b }
        """;

    private static string TT(string body) => Head + "sections:\n  - id: s\n    fields:\n      - id: t\n        type: text-table\n" + body;

    [Fact]
    public void Accepts_TextTable_HarmExample() =>
        ((Action)(() => Parse(HarmYaml))).Should().NotThrow();

    [Fact]
    public void Rejects_TextTableWithoutRows() =>
        ((Action)(() => Parse(TT("")))).Should().Throw<SchemaValidationException>().WithMessage("*table_rows*");

    [Fact]
    public void Rejects_TextTableRowWithoutCells() =>
        ((Action)(() => Parse(TT("        table_rows:\n          - { id: r1 }\n"))))
            .Should().Throw<SchemaValidationException>().WithMessage("*cell*");

    [Fact]
    public void Rejects_DuplicateRowId() =>
        ((Action)(() => Parse(TT(
            "        table_rows:\n" +
            "          - { id: r1, cells: [ { id: a } ] }\n" +
            "          - { id: r1, cells: [ { id: a } ] }\n"))))
            .Should().Throw<SchemaValidationException>().WithMessage("*Duplicate*");

    [Fact]
    public void Rejects_DuplicateCellIdInRow() =>
        ((Action)(() => Parse(TT(
            "        table_rows:\n" +
            "          - { id: r1, cells: [ { id: a }, { id: a } ] }\n"))))
            .Should().Throw<SchemaValidationException>().WithMessage("*Duplicate*");

    [Fact]
    public void Accepts_SameCellIdInDifferentRows() =>
        ((Action)(() => Parse(TT(
            "        table_rows:\n" +
            "          - { id: r1, cells: [ { id: a } ] }\n" +
            "          - { id: r2, cells: [ { id: a } ] }\n")))).Should().NotThrow();

    [Fact]
    public void Rejects_TextTableZeroWidth() =>
        ((Action)(() => Parse(TT(
            "        table_rows:\n" +
            "          - { id: r1, cells: [ { id: a, width: 0 } ] }\n"))))
            .Should().Throw<SchemaValidationException>().WithMessage("*width*");

    [Fact]
    public void Rejects_TextTableInsideRepeatable()
    {
        var act = () => Parse("""
            meta: { game: g, sheet_type: character, version: "1" }
            sections:
              - id: s
                fields:
                  - id: rows
                    type: repeatable
                    item_fields:
                      - id: t
                        type: text-table
                        table_rows:
                          - { id: r1, cells: [ { id: a } ] }
            """);
        act.Should().Throw<SchemaValidationException>().WithMessage("*repeatable*");
    }

    // ---- clock / triangle-toggle ----

    private static string One(string field) => Head + "sections:\n  - id: s\n    fields:\n      - " + field + "\n";

    [Fact] public void Accepts_Clock() =>
        ((Action)(() => Parse(One("{ id: c, type: clock, segments: 4 }")))).Should().NotThrow();

    [Fact] public void Accepts_ClockWithColorAndDefault() =>
        ((Action)(() => Parse(One("{ id: c, type: clock, segments: 6, color: purple, default: 2 }")))).Should().NotThrow();

    [Fact] public void Rejects_ClockWithoutSegments() =>
        ((Action)(() => Parse(One("{ id: c, type: clock }"))))
            .Should().Throw<SchemaValidationException>().WithMessage("*segments*");

    [Fact] public void Rejects_ClockSegmentsTooFew() =>
        ((Action)(() => Parse(One("{ id: c, type: clock, segments: 1 }"))))
            .Should().Throw<SchemaValidationException>().WithMessage("*segments*");

    [Fact] public void Rejects_ClockSegmentsTooMany() =>
        ((Action)(() => Parse(One("{ id: c, type: clock, segments: 13 }"))))
            .Should().Throw<SchemaValidationException>().WithMessage("*segments*");

    [Fact] public void Rejects_ClockUnknownColor() =>
        ((Action)(() => Parse(One("{ id: c, type: clock, segments: 4, color: pink }"))))
            .Should().Throw<SchemaValidationException>().WithMessage("*color*");

    [Fact] public void Rejects_ClockDefaultOutOfRange() =>
        ((Action)(() => Parse(One("{ id: c, type: clock, segments: 4, default: 9 }"))))
            .Should().Throw<SchemaValidationException>().WithMessage("*default*");

    [Fact] public void Accepts_ClockDefaultWithinRange() =>
        ((Action)(() => Parse(One("{ id: c, type: clock, segments: 4, default: 4 }")))).Should().NotThrow();

    [Fact] public void Accepts_TriangleToggle()
    {
        ((Action)(() => Parse(One("{ id: t, label: Bluecoats, type: triangle-toggle }")))).Should().NotThrow();
        ((Action)(() => Parse(One("{ id: t, type: triangle-toggle, color: green }")))).Should().NotThrow();
    }

    [Fact] public void Rejects_TriangleToggleUnknownColor() =>
        ((Action)(() => Parse(One("{ id: t, type: triangle-toggle, color: pink }"))))
            .Should().Throw<SchemaValidationException>().WithMessage("*color*");

    [Fact] public void Rejects_TextTableNullCells_WithValidationError() =>
        ((Action)(() => Parse(TT("        table_rows:\n          - id: r1\n            cells:\n"))))
            .Should().Throw<SchemaValidationException>().WithMessage("*cell*");

    [Fact] public void Rejects_TextTableNullRowEntry_WithValidationError() =>
        ((Action)(() => Parse(TT("        table_rows:\n          -\n"))))
            .Should().Throw<SchemaValidationException>().WithMessage("*id*");
}
