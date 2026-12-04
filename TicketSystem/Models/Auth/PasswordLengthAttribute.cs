using System.ComponentModel.DataAnnotations;
using System.Text;

namespace TicketSystem.Models.Auth;

public sealed class PasswordLengthAttribute : ValidationAttribute
{
    public PasswordLengthAttribute() : base("The password must be at most 72 UTF-8 bytes.")
    {
    }

    public override bool IsValid(object? value) =>
        value is null || value is string password && Encoding.UTF8.GetByteCount(password) <= 72;
}
