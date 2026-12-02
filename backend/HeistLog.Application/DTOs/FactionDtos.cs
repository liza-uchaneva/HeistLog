namespace HeistLog.Application.DTOs;

public record FactionSummaryDto(
    Guid Id, string Name, string? Description, string? ImageUrl,
    bool IsHiddenFromPlayers, int CrewStatus, int MemberCount);

public record FactionMemberDto(Guid PersonId, string Name, string? ImageUrl, bool IsHiddenFromPlayers);

// One row of "how they see others" / "how others see them". Value 0 = Neutral (no stored row).
public record FactionRelationDto(Guid FactionId, string Name, string? ImageUrl, int Value, bool IsHiddenFromPlayers);

public record FactionDto(
    Guid Id, string Name, string? Description, string? ImageUrl,
    bool IsHiddenFromPlayers, int CrewStatus,
    IReadOnlyList<EntityNoteDto> Notes,
    IReadOnlyList<LinkedClockDto> LinkedClocks,
    IReadOnlyList<FactionMemberDto> Members,
    IReadOnlyList<FactionRelationDto> Outgoing,
    IReadOnlyList<FactionRelationDto> Incoming,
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

// The relationships map: the crew node ("crew") plus one node per faction; edges are
// faction→faction relationships and crew→faction statuses (0 is never an edge).
// X/Y: the GM-saved map position; null = not placed yet (the map lays it out).
public record FactionGraphNodeDto(string Id, string Name, string? ImageUrl, bool IsCrew, bool IsHidden, double? X, double? Y);
public record FactionGraphEdgeDto(string From, string To, int Value);
public record FactionGraphDto(IReadOnlyList<FactionGraphNodeDto> Nodes, IReadOnlyList<FactionGraphEdgeDto> Edges);
