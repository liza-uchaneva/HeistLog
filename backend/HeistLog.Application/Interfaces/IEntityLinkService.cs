using HeistLog.Application.DTOs;

namespace HeistLog.Application.Interfaces;

// Links between people and factions. GM only; reads happen through the person/faction DTOs and the graph.
public interface IEntityLinkService
{
    Task<EntityLinkResult> CreateAsync(Guid gameId, string userId, EntityLinkInput input);
    Task<EntityLinkResult> UpdateAsync(Guid gameId, Guid linkId, string userId, EntityLinkInput input);
    Task<EntityLinkResult> DeleteAsync(Guid gameId, Guid linkId, string userId);
}
