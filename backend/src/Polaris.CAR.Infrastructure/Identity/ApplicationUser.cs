using Microsoft.AspNetCore.Identity;

namespace Polaris.CAR.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
}
