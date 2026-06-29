namespace HeistLog.Application.Schema;

public sealed class SchemaValidationException(string message) : Exception(message);
