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
              game: "Blades in the Dark"
              sheet_type: crew
              version: "1.0"
            sections:
              - id: header
                label: HEADER
                fields:
                  - { id: name, label: NAME, type: text }
            """;

        var schema = _parser.Parse(yaml);

        schema.Meta.Game.Should().Be("Blades in the Dark");
        schema.Meta.SheetType.Should().Be("crew");
        schema.Sections.Should().HaveCount(1);
        schema.Sections[0].Fields[0].Type.Should().Be("text");
    }

    [Fact]
    public void ToJson_FromJson_RoundTrips()
    {
        var yaml = """
            meta: { game: "BitD", sheet_type: crew, version: "1.0" }
            sections:
              - id: s1
                fields:
                  - { id: rep, label: REP, type: track, max: 12 }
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
            meta: { game: BitD, sheet_type: crew, version: "1.0" }
            sections:
              - id: s
                fields:
                  - id: reputation
                    type: dual-track
                    max: 12
                    left:  { id: rep, label: REP, color: gold }
                    right: { id: turf, label: TURF, max: 6, color: blue }
                  - id: hold
                    type: radio
                    options: [Weak, Strong]
                  - id: abilities
                    type: option-list
                    choices:
                      - { id: deadly, label: Deadly, description: "harm +1" }
                      - { id: veteran, label: Veteran, count: 2 }
            """;

        var schema = _parser.Parse(yaml);
        var fields = schema.Sections[0].Fields;

        fields[0].Left!.Id.Should().Be("rep");
        fields[0].Right!.Max.Should().Be(6);
        fields[1].Options.Should().Equal("Weak", "Strong");
        fields[2].Choices.Should().HaveCount(2);
        fields[2].Choices![1].Count.Should().Be(2);
    }
}
