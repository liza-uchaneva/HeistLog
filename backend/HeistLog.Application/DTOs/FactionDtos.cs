namespace HeistLog.Application.DTOs;

public record FactionSummaryDto(
    Guid Id, string Name, string? Description, string? ImageUrl,
    bool IsHiddenFromPlayers, int CrewStatus, int MemberCount);

// IsHiddenFromPlayers: the person is hidden. IsMembershipHidden: only this membership is.
public record FactionMemberDto(Guid PersonId, string Name, string? ImageUrl, bool IsHiddenFromPlayers, bool IsMembershipHidden);


public record FactionDto(
    Guid Id, string Name, string? Description, string? ImageUrl,
    bool IsHiddenFromPlayers, int CrewStatus,
    IReadOnlyList<EntityNoteDto> Notes,
    IReadOnlyList<LinkedClockDto> LinkedClocks,
    IReadOnlyList<FactionMemberDto> Members,
    IReadOnlyList<EntityLinkDto> Links,
    Guid? SheetId);

// NotifyPlayers: whether the change touches anything players can see, so the
// controller knows whether to send FactionsChanged to the players group too.
public record FactionChange(bool NotifyPlayers);
public record FactionResult(FactionDto Faction, bool NotifyPlayers);
public record FactionNoteResult(EntityNoteDto Note, bool NotifyPlayers);
public record FactionNoteDeleteResult(EntityNoteDeleteResult Deleted, bool NotifyPlayers);

// A faction badge on a person's card.
public record FactionBadgeDto(Guid Id, string Name, string? ImageUrl);

// The game's faction template.
public record FactionTemplateDto(Guid TemplateId, string Name);

// The relationships map: the crew node ("crew"), one node per faction, and the people who have a
// visible link or were added by the GM. Edges are links between people/factions (Kind "link": Id = link id; Label/Color/IsMutual/IsHidden set; Value null)
// and crew→faction statuses (Kind "crew": Id = "crew|{factionId}"; Value set; 0 is never an edge).
// X/Y: the GM-saved map position; null = not placed yet (the map lays it out).
// Kind: "crew", "faction" or "person". IsOnMap: the person was added by hand (false otherwise).
// Badges: a person's faction memberships the viewer may see, by faction name; empty otherwise.
public record FactionGraphNodeDto(
    string Id, string Kind, string Name, string? ImageUrl, bool IsHidden, double? X, double? Y,
    bool IsOnMap, IReadOnlyList<FactionBadgeDto> Badges);
public record FactionGraphEdgeDto(
    string Id, string Kind, string From, string To, int? Value,
    string? Label, string? Color, bool IsMutual, bool IsHidden);
public record FactionGraphDto(IReadOnlyList<FactionGraphNodeDto> Nodes, IReadOnlyList<FactionGraphEdgeDto> Edges);
