using HeistLog.Application.DTOs;

namespace HeistLog.Application.Interfaces;

public interface IPlaybookService
{
    Task<IReadOnlyList<PlaybookDto>> ListAsync(Guid gameId, string userId);
    Task<PlaybookDto> AddAsync(Guid gameId, string userId, Guid templateId);
    Task RemoveAsync(Guid gameId, string userId, Guid playbookId);
}
