using System.Text.Json;
using FluentAssertions;
using HeistLog.Application.Schema;
using HeistLog.Infrastructure.Schema;
using Xunit;

namespace HeistLog.Tests.Sheets;

public class FieldPathResolverTests
{
    private readonly ISchemaParser _parser = new SchemaParser();
    private readonly IFieldPathResolver _resolver = new FieldPathResolver();
    private SheetSchema S => _parser.Parse(ValidTemplates.FullCrew);
    private static JsonElement J(string json) => JsonDocument.Parse(json).RootElement;

    [Fact] public void Track_InRange_Ok() =>
        _resolver.Validate(S, "track_labeled", J("4")).Should().BeNull();

    [Fact] public void Track_OutOfRange_Rejected() =>
        _resolver.Validate(S, "track_labeled", J("99")).Should().NotBeNull();

    [Fact] public void DualTrack_Side_InRange_Ok() =>
        _resolver.Validate(S, "dual_asymmetric.primary", J("10")).Should().BeNull();

    [Fact] public void DualTrack_RightSide_RespectsRightMax() =>
        _resolver.Validate(S, "dual_asymmetric.secondary", J("5")).Should().NotBeNull(); // right max is 4

    [Fact] public void Radio_NotInOptions_Rejected() =>
        _resolver.Validate(S, "radio_two", J("\"Foo\"")).Should().NotBeNull();

    [Fact] public void Radio_InOptions_Ok() =>
        _resolver.Validate(S, "radio_two", J("\"On\"")).Should().BeNull();

    [Fact] public void UnknownPath_Rejected() =>
        _resolver.Validate(S, "nope.nope", J("1")).Should().NotBeNull();

    [Fact] public void Grid_FixedCell_Rejected() =>
        _resolver.Validate(S, "grid_connected.r1c1", J("true")).Should().NotBeNull(); // Anchor is fixed

    [Fact] public void Grid_NormalCell_Ok() =>
        _resolver.Validate(S, "grid_connected.r1c2", J("true")).Should().BeNull();

    [Fact] public void OptionList_CountedOption_RangeChecked() =>
        _resolver.Validate(S, "options_demo.opt_counted", J("4")).Should().NotBeNull(); // count 3

    [Fact] public void OptionList_BoolOption_Ok() =>
        _resolver.Validate(S, "options_demo.opt_plain", J("true")).Should().BeNull();

    [Fact] public void Xp_Track_Ok() =>
        _resolver.Validate(S, "xp_demo.track", J("8")).Should().BeNull();

    [Fact] public void Xp_Blank_String_Ok() =>
        _resolver.Validate(S, "xp_demo.objective", J("\"exploration\"")).Should().BeNull();

    [Fact] public void NotesEntry_AnyString_Ok() =>
        _resolver.Validate(S, "notes_custom.abc-123", J("\"hi\"")).Should().BeNull();

    [Fact] public void NotesEntry_NullDelete_Ok() =>
        _resolver.Validate(S, "notes_custom.abc-123", null).Should().BeNull();

    [Fact] public void RepeatableLeaf_Badge_Ok() =>
        _resolver.Validate(S, "blocks_dynamic[0].flags.alert", J("true")).Should().BeNull();

    [Fact] public void RepeatableLeaf_Text_Ok() =>
        _resolver.Validate(S, "rows_fixed[0].entry", J("\"anything\"")).Should().BeNull();

    [Fact] public void Repeatable_FixedIndexOutOfRange_Rejected() =>
        _resolver.Validate(S, "rows_fixed[3].entry", J("\"x\"")).Should().NotBeNull(); // count 3

    [Fact]
    public void Label_SubField_NotEditable_Rejected()
    {
        var schema = _parser.Parse("""
            meta: { game: g, sheet_type: reference, version: "1" }
            sections:
              - id: c
                fields:
                  - id: contacts
                    type: repeatable
                    count: 2
                    item_fields:
                      - { id: name, type: label }
            """);
        // a label is static/non-editable: PATCHing it is rejected
        _resolver.Validate(schema, "contacts[0].name", J("\"x\"")).Should().NotBeNull();
    }

    // ---- text-table ----

    private SheetSchema Harm => _parser.Parse(SchemaValidatorTests.HarmYaml);

    [Fact] public void TextTable_Cell_String_Ok() =>
        _resolver.Validate(Harm, "harm.lesser.b", J("\"Bruised\"")).Should().BeNull();

    [Fact] public void TextTable_Cell_Null_Ok() =>
        _resolver.Validate(Harm, "harm.lesser.b", null).Should().BeNull();

    [Fact] public void TextTable_UnknownRow_Rejected() =>
        _resolver.Validate(Harm, "harm.nope.a", J("\"x\"")).Should().NotBeNull();

    [Fact] public void TextTable_UnknownCell_Rejected() =>
        _resolver.Validate(Harm, "harm.severe.b", J("\"x\"")).Should().NotBeNull();

    [Fact] public void TextTable_NonString_Rejected() =>
        _resolver.Validate(Harm, "harm.lesser.a", J("5")).Should().NotBeNull();

    [Fact] public void TextTable_MissingCellSegment_Rejected() =>
        _resolver.Validate(Harm, "harm.lesser", J("\"x\"")).Should().NotBeNull();

    [Fact] public void TextTable_TooDeep_Rejected() =>
        _resolver.Validate(Harm, "harm.lesser.a.x", J("\"x\"")).Should().NotBeNull();

    // ---- clock / triangle-toggle ----

    private SheetSchema CT => _parser.Parse("""
        meta: { game: g, sheet_type: character, version: "1" }
        sections:
          - id: s
            fields:
              - { id: healing, type: clock, segments: 4 }
              - { id: standing, type: triangle-toggle }
        """);

    [Fact] public void Clock_InRange_Ok()
    {
        _resolver.Validate(CT, "healing", J("4")).Should().BeNull();
        _resolver.Validate(CT, "healing", J("0")).Should().BeNull();
    }

    [Fact] public void Clock_OutOfRange_Rejected()
    {
        _resolver.Validate(CT, "healing", J("5")).Should().NotBeNull();
        _resolver.Validate(CT, "healing", J("-1")).Should().NotBeNull();
    }

    [Fact] public void Clock_NonInt_Rejected() =>
        _resolver.Validate(CT, "healing", J("\"2\"")).Should().NotBeNull();

    [Fact] public void Clock_ExtraSegment_Rejected() =>
        _resolver.Validate(CT, "healing.x", J("1")).Should().NotBeNull();

    [Fact] public void Triangle_UpDown_Bool_Ok()
    {
        _resolver.Validate(CT, "standing.up", J("true")).Should().BeNull();
        _resolver.Validate(CT, "standing.down", J("true")).Should().BeNull();
    }

    [Fact] public void Triangle_MissingSegment_Rejected() =>
        _resolver.Validate(CT, "standing", J("true")).Should().NotBeNull();

    [Fact] public void Triangle_UnknownSegment_Rejected() =>
        _resolver.Validate(CT, "standing.left", J("true")).Should().NotBeNull();

    [Fact] public void Triangle_NonBool_Rejected() =>
        _resolver.Validate(CT, "standing.up", J("1")).Should().NotBeNull();
}
