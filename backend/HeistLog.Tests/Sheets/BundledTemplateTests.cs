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
                "HeistLog.Api", "SeedData", "templates", "heistlog-field-reference.yaml");
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        throw new FileNotFoundException("heistlog-field-reference.yaml not found by walking up from test output.");
    }

    // The published app (Docker image) has no source tree to walk up to: the templates must be
    // copied next to the app. The test output gets them the same way, through the project reference.
    [Fact]
    public void BundledTemplates_FoundNextToApp()
    {
        File.Exists(Path.Combine(AppContext.BaseDirectory, "SeedData", "templates", "heistlog-field-reference.yaml"))
            .Should().BeTrue();
    }

    [Fact]
    public void BundledReferenceTemplate_ParsesValidatesAndRoundTrips()
    {
        var yaml = File.ReadAllText(FindTemplate());
        var parser = new SchemaParser();

        var schema = parser.Parse(yaml);          // throws if invalid
        schema.Meta.Game.Should().Be("HeistLog");
        schema.Sections.Should().NotBeEmpty();

        var json = parser.ToJson(schema);
        var back = parser.FromJson(json);
        back.Sections.Count.Should().Be(schema.Sections.Count);
    }
}
