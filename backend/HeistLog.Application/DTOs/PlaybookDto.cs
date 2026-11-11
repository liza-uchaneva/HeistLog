namespace HeistLog.Application.DTOs;

public record PlaybookDto(Guid Id, Guid TemplateId, string Name, int SortOrder);
