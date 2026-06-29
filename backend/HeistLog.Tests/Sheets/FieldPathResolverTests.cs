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
        _resolver.Validate(S, "tier", J("4")).Should().BeNull();

    [Fact] public void Track_OutOfRange_Rejected() =>
        _resolver.Validate(S, "tier", J("99")).Should().NotBeNull();

    [Fact] public void DualTrack_Side_InRange_Ok() =>
        _resolver.Validate(S, "rep_track.rep", J("12")).Should().BeNull();

    [Fact] public void DualTrack_RightSide_RespectsRightMax() =>
        _resolver.Validate(S, "rep_track.turf", J("7")).Should().NotBeNull(); // turf max is 6

    [Fact] public void Radio_NotInOptions_Rejected() =>
        _resolver.Validate(S, "hold", J("\"Foo\"")).Should().NotBeNull();

    [Fact] public void Radio_InOptions_Ok() =>
        _resolver.Validate(S, "hold", J("\"Strong\"")).Should().BeNull();

    [Fact] public void UnknownPath_Rejected() =>
        _resolver.Validate(S, "nope.nope", J("1")).Should().NotBeNull();

    [Fact] public void Grid_FixedCell_Rejected() =>
        _resolver.Validate(S, "turf.r1c1", J("true")).Should().NotBeNull(); // Lair is fixed

    [Fact] public void Grid_NormalCell_Ok() =>
        _resolver.Validate(S, "turf.r1c2", J("true")).Should().BeNull();

    [Fact] public void OptionList_CountedOption_RangeChecked() =>
        _resolver.Validate(S, "special_abilities.veteran", J("3")).Should().NotBeNull(); // count 2

    [Fact] public void OptionList_BoolOption_Ok() =>
        _resolver.Validate(S, "special_abilities.deadly", J("true")).Should().BeNull();

    [Fact] public void Xp_Track_Ok() =>
        _resolver.Validate(S, "crew_xp.track", J("8")).Should().BeNull();

    [Fact] public void Xp_Blank_String_Ok() =>
        _resolver.Validate(S, "crew_xp.operation_type", J("\"smuggling\"")).Should().BeNull();

    [Fact] public void NotesEntry_AnyString_Ok() =>
        _resolver.Validate(S, "crew_notes.abc-123", J("\"hi\"")).Should().BeNull();

    [Fact] public void NotesEntry_NullDelete_Ok() =>
        _resolver.Validate(S, "crew_notes.abc-123", null).Should().BeNull();

    [Fact] public void RepeatableLeaf_Badge_Ok() =>
        _resolver.Validate(S, "cohorts[0].status.weak", J("true")).Should().BeNull();

    [Fact] public void RepeatableLeaf_Text_Ok() =>
        _resolver.Validate(S, "contacts[0].name", J("\"Dowler\"")).Should().BeNull();

    [Fact] public void Repeatable_FixedIndexOutOfRange_Rejected() =>
        _resolver.Validate(S, "contacts[9].name", J("\"x\"")).Should().NotBeNull(); // count 4
}
