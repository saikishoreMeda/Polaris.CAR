public class Audit : BaseModel
{
    public int IncidentId { get; set; }
    public string IncidentNumber { get; set; } = string.Empty;
    public int ActorId { get; set; }
    public User Actor { get; set; } = null!;
    public string ActorRole { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Changes { get; set; } = string.Empty;
}