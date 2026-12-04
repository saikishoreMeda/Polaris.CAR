using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.TestHost;
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Polaris.CAR.IntegrationTests;

public class ApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client = factory.WithWebHostBuilder(host => host.ConfigureTestServices(services => services.AddDataProtection().UseEphemeralDataProtectionProvider())).CreateClient(new()
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });

    [Fact]
    public async Task HealthIsPublic()
    {
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("/api/v1/cars")]
    [InlineData("/api/v1/dashboard/summary")]
    [InlineData("/api/v1/cars/a4d65a8d-2153-4e09-b0a1-739482649a89/history")]
    [InlineData("/api/v1/cars/a4d65a8d-2153-4e09-b0a1-739482649a89/attachments")]
    public async Task ProtectedRoutesChallengeAnonymousRequests(string path)
    {
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LoginRequiresCsrfToken()
    {
        using var body = new StringContent("""{"usernameOrEmail":"demo","password":"example"}""", System.Text.Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/auth/login", body);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

    }

    [Fact]
    public async Task SwaggerDocumentIsGenerated()
    {
        var response = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/api/v1/cars", await response.Content.ReadAsStringAsync());
    }
}
