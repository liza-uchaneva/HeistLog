using FluentAssertions;
using HeistLog.Application.Schema;
using HeistLog.Infrastructure.Schema;
using Xunit;

namespace HeistLog.Tests.Sheets;

public class BundledTemplateTests
{
    private static string FindTemplate()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName,
                "HeistLog.Api", "SeedData", "templates", "bitd-shadows-crew.yaml");
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        throw new FileNotFoundException("bitd-shadows-crew.yaml not found by walking up from test output.");
    }

    [Fact]
    public void BundledCrewTemplate_ParsesValidatesAndRoundTrips()
    {
        var yaml = File.ReadAllText(FindTemplate());
        var parser = new SchemaParser();

        var schema = parser.Parse(yaml);          // throws if invalid
        schema.Meta.Game.Should().Be("Blades in the Dark");
        schema.Sections.Should().NotBeEmpty();

        var json = parser.ToJson(schema);
        var back = parser.FromJson(json);
        back.Sections.Count.Should().Be(schema.Sections.Count);
    }
}
