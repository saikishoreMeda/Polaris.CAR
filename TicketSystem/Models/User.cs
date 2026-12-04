public class User: BaseModel
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public int UserRoleId { get; set; }
    public UserRole UserRole { get; set; } = null!;
}