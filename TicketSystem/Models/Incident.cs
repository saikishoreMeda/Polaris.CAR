public class Incident: BaseModel
{
    public string Title { get; set; }
    public string Description { get; set; }
    public DateTime IncidentDate { get; set; }
    public int UserId { get; set; }
    public User user { get; set; }
}