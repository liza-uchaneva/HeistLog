using HeistLog.Application.DTOs;

namespace HeistLog.Application.Interfaces;

public interface ITemplateService
{
    Task<TemplateDto> UploadAsync(string ownerId, string yaml);
    Task<IReadOnlyList<TemplateDto>> ListAsync(string ownerId);
    Task DeleteAsync(string ownerId, Guid templateId);
    Task<string> GetSchemaJsonAsync(string ownerId, Guid templateId);
}
