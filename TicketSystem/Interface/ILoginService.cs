using TicketSystem.Models.Auth;

public interface ILoginService
{
    Task<(RegistrationStatus Status, AccountResponse? Account)> RegisterAsync(
        RegisterRequest request, CancellationToken cancellationToken);

    Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    Task<AccountResponse?> GetAccountAsync(int id, CancellationToken cancellationToken);
}