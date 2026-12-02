namespace HeistLog.Application.DTOs;

public static class LinkColors
{
    public static readonly string[] All = ["red", "amber", "green", "blue", "purple", "grey"];
}

// One link as seen from one end (a person's card or a faction's page). Direction is relative to
// that end: "out" (this → other) or "in" (other → this). OtherKind: "person" or "faction".
public record EntityLinkDto(
    Guid Id, Guid OtherId, string OtherKind, string OtherName, bool OtherIsHidden,
    string Direction, string Label, string Color, bool IsMutual, bool IsHiddenFromPlayers);

public record EntityLinkInput(
    Guid FromId, Guid ToId, string Label, string Color, bool IsMutual, bool IsHiddenFromPlayers);
public record EntityLinkCreated(Guid Id);
// NotifyPlayers: the link was player-visible before or after the change.
public record EntityLinkResult(Guid LinkId, bool NotifyPlayers);
