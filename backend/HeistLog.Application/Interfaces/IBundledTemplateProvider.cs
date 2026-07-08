using HeistLog.Application.DTOs;

namespace HeistLog.Application.Interfaces;

public interface IBundledTemplateProvider
{
    IReadOnlyList<BundledTemplateDto> List();

    /// <summary>Raw YAML for a known bundled file, or null if the name is unknown/unsafe.</summary>
    string? ReadYaml(string fileName);
}
