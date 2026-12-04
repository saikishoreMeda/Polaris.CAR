namespace TicketSystem.Options;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public string DBUrl { get; set; } = string.Empty;
}
