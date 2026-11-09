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
}
