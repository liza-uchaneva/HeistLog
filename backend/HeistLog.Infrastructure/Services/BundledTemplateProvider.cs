using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Application.Schema;

namespace HeistLog.Infrastructure.Services;

public class BundledTemplateProvider(ISchemaParser parser) : IBundledTemplateProvider
{
    // Next to the app when published (SeedData is copied to the output), otherwise in the source
    // tree (walking up from bin/ during development).
    private static string? FindDir()
    {
        var beside = Path.Combine(AppContext.BaseDirectory, "SeedData", "templates");
        if (Directory.Exists(beside)) return beside;
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "HeistLog.Api", "SeedData", "templates");
            if (Directory.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        return null;
    }

    public IReadOnlyList<BundledTemplateDto> List()
    {
        var dir = FindDir();
        if (dir == null) return [];
        var result = new List<BundledTemplateDto>();
        foreach (var path in Directory.EnumerateFiles(dir, "*.yaml"))
        {
            try
            {
                var schema = parser.Parse(File.ReadAllText(path));
                var name = schema.Meta.Variant is { Length: > 0 } v
                    ? $"{v} {schema.Meta.SheetType}"
                    : $"{schema.Meta.Game} {schema.Meta.SheetType}";
                result.Add(new BundledTemplateDto(name, schema.Meta.Game, schema.Meta.SheetType, Path.GetFileName(path)));
            }
            catch (SchemaValidationException) { /* skip malformed bundled files */ }
        }
        return result;
    }

    public string? ReadYaml(string fileName)
    {
        var dir = FindDir();
        if (dir == null) return null;
        // Only serve a file whose exact name we enumerate — blocks traversal and unknown names.
        var match = Directory.EnumerateFiles(dir, "*.yaml")
            .FirstOrDefault(p => Path.GetFileName(p) == fileName);
        return match == null ? null : File.ReadAllText(match);
    }
}
