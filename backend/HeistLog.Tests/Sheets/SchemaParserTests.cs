using FluentAssertions;
using HeistLog.Application.Schema;
using HeistLog.Infrastructure.Schema;
using Xunit;

namespace HeistLog.Tests.Sheets;

public class SchemaParserTests
{
    private readonly ISchemaParser _parser = new SchemaParser();

    [Fact]
    public void Parse_ValidMinimalTemplate_ReturnsSchema()
    {
        var yaml = """
            meta:
              game: "HeistLog"
              sheet_type: crew
              version: "1.0"
            sections:
              - id: header
                label: HEADER
                fields:
                  - { id: name, label: NAME, type: text }
            """;

        var schema = _parser.Parse(yaml);

        schema.Meta.Game.Should().Be("HeistLog");
        schema.Meta.SheetType.Should().Be("crew");
        schema.Sections.Should().HaveCount(1);
        schema.Sections[0].Fields[0].Type.Should().Be("text");
    }

    [Fact]
    public void ToJson_FromJson_RoundTrips()
    {
        var yaml = """
            meta: { game: "HeistLog", sheet_type: crew, version: "1.0" }
            sections:
              - id: s1
                fields:
                  - { id: meter, label: METER, type: track, max: 12 }
            """;

        var schema = _parser.Parse(yaml);
        var json = _parser.ToJson(schema);
        var back = _parser.FromJson(json);

        back.Sections[0].Fields[0].Max.Should().Be(12);
        back.Sections[0].Fields[0].Type.Should().Be("track");
    }

    [Fact]
    public void Parse_DualTrackAndChoices_BindsCorrectly()
    {
        var yaml = """
            meta: { game: HeistLog, sheet_type: reference, version: "1.0" }
            sections:
              - id: s
                fields:
                  - id: meter
                    type: dual-track
                    max: 12
                    left:  { id: alpha, label: ALPHA, color: gold }
                    right: { id: beta, label: BETA, max: 6, color: blue }
                  - id: state
                    type: radio
                    options: [Idle, Busy]
                  - id: perks
                    type: option-list
                    choices:
                      - { id: first, label: First, description: "a perk" }
                      - { id: second, label: Second, count: 2 }
            """;

        var schema = _parser.Parse(yaml);
        var fields = schema.Sections[0].Fields;

        fields[0].Left!.Id.Should().Be("alpha");
        fields[0].Right!.Max.Should().Be(6);
        fields[1].Options.Should().Equal("Idle", "Busy");
        fields[2].Choices.Should().HaveCount(2);
        fields[2].Choices![1].Count.Should().Be(2);
    }

    [Fact]
    public void Parse_CheckboxGroupWithGroups_BindsAndRoundTrips()
    {
        var yaml = """
            meta: { game: HeistLog, sheet_type: crew, version: "1.0" }
            sections:
              - id: s
                fields:
                  - { id: vaults, label: VAULTS, type: checkbox-group, count: 12, groups: [4, 8] }
            """;

        var schema = _parser.Parse(yaml);
        schema.Sections[0].Fields[0].Groups.Should().Equal(4, 8);

        // survives the JSON round-trip that persists the schema for the frontend
        var back = _parser.FromJson(_parser.ToJson(schema));
        back.Sections[0].Fields[0].Groups.Should().Equal(4, 8);
    }
}
