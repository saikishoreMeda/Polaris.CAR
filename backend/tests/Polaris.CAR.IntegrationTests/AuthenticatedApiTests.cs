using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Domain.Constants;
using Polaris.CAR.Domain.Entities;
using Polaris.CAR.Domain.Enums;
using Polaris.CAR.Infrastructure.Identity;
using Polaris.CAR.Infrastructure.Persistence;

namespace Polaris.CAR.IntegrationTests;

public sealed class AuthenticatedApiTests
{
    private static readonly string TestPassword = $"test-only-{Guid.NewGuid():N}-A1!";
    private static readonly JsonSerializerOptions WireJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
    private const string FixtureVersion = "AAAAAAAAAAE=";
    private static readonly Guid CAR = Guid.Parse("6207dc1b-b226-44b1-a2dd-16a4e675f306");

    [Fact]
    public async Task CookieAuthenticationHonorsRoleCsrfAndLogout()
    {
        using var factory = CreateApp();
        await SeedAsync(factory);
        using var client = Client(factory);
        using var invalid = await PostAsync(client, "/auth/login", new LoginRequest("owner", TestPassword + "!"));
        Assert.Equal(HttpStatusCode.Unauthorized, invalid.StatusCode);
        using var roleless = await PostAsync(client, "/auth/login", new LoginRequest("roleless", TestPassword));
        Assert.Equal(HttpStatusCode.Forbidden, roleless.StatusCode);

        await LoginAsync(client, "owner");
        var session = await client.GetFromJsonAsync<LoginResponse>("/auth/session");
        Assert.Contains(CarRoles.Owner, session!.Roles);
        using var noToken = await client.PostAsJsonAsync("/auth/logout", new { });
        Assert.Equal(HttpStatusCode.BadRequest, noToken.StatusCode);
        using var logout = await PostAsync(client, "/auth/logout", new { });
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        using var loggedOut = await client.GetAsync("/api/v1/cars");
        Assert.Equal(HttpStatusCode.Unauthorized, loggedOut.StatusCode);
    }

    [Fact]
    public async Task ChecksOwnershipWorkflowConcurrencyAndCreatesAuditAndOutbox()
    {
        using var factory = CreateApp();
        await SeedAsync(factory);
        using var other = Client(factory);
        using var owner = Client(factory);
        using var approver = Client(factory);
        await LoginAsync(other, "other");
        await LoginAsync(owner, "owner");
        await LoginAsync(approver, "approver");

        var path = $"/api/v1/cars/{CAR}/transitions";
        using var forbidden = await PostAsync(other, path, new CarTransitionRequest(CarStatus.Verification, FixtureVersion, null));
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        using var badVersion = await PostAsync(owner, path, new CarTransitionRequest(CarStatus.Verification, "AAAAAAAAAAI=", null));
        Assert.Equal(HttpStatusCode.Conflict, badVersion.StatusCode);
        using var skippedStage = await PostAsync(owner, path, new CarTransitionRequest(CarStatus.Closed, FixtureVersion, null));
        Assert.Equal(HttpStatusCode.Conflict, skippedStage.StatusCode);
        using var advanced = await PostAsync(owner, path, new CarTransitionRequest(CarStatus.Verification, FixtureVersion, null));
        Assert.Equal(HttpStatusCode.OK, advanced.StatusCode);
        using var missingReason = await PostAsync(approver, path, new CarTransitionRequest(CarStatus.CorrectiveAction, FixtureVersion, null));
        Assert.Equal(HttpStatusCode.BadRequest, missingReason.StatusCode);
        using var rejected = await PostAsync(approver, path, new CarTransitionRequest(CarStatus.CorrectiveAction, FixtureVersion, "Synthetic rejection"));
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);

        var list = await owner.GetFromJsonAsync<PagedResponse<CarListResponse>>(
            "/api/v1/cars?search=metal&status=CorrectiveAction&sortBy=createdAt&pageSize=5", WireJson);
        Assert.Equal(1, list!.TotalCount);
        Assert.Equal(CAR, Assert.Single(list.Items).Id);
        var noMatch = await owner.GetFromJsonAsync<PagedResponse<CarListResponse>>(
            "/api/v1/cars?search=missing-fixture", WireJson);
        Assert.Empty(noMatch!.Items);
        var history = await approver.GetFromJsonAsync<CarHistoryResponse[]>($"/api/v1/cars/{CAR}/history");
        Assert.Equal(2, history!.Length);
        Assert.Contains(history, row => row.Comment == "Synthetic rejection");
        var dashboard = await owner.GetFromJsonAsync<DashboardSummaryResponse>("/api/v1/dashboard/summary", WireJson);
        Assert.Equal(1, dashboard!.Total);
        Assert.Equal(1, dashboard.ByStatus[CarStatus.CorrectiveAction]);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var notices = await db.NotificationOutbox.ToListAsync();
        Assert.Equal(2, notices.Count);
        Assert.All(notices, row =>
        {
            Assert.Equal(NotificationType.Email, row.Type);
            Assert.DoesNotContain("Synthetic rejection", row.Payload);
            Assert.DoesNotContain("Test-only corrective action", row.Payload);
        });
    }

    [Fact]
    public async Task AttachmentDownloadNeedsAuthenticationAndRemovalHidesTheFile()
    {
        var folder = Path.Combine(Path.GetTempPath(), "polaris-api-tests-" + Guid.NewGuid().ToString("N"));
        using var factory = CreateApp(folder);
        try
        {
            await SeedAsync(factory);
            using var owner = Client(factory);
            using var other = Client(factory);
            using var anonymous = Client(factory);
            await LoginAsync(owner, "owner");
            await LoginAsync(other, "other");
            var attachments = $"/api/v1/cars/{CAR}/attachments";
            using var forbidden = await UploadAsync(other, attachments, "measurement.txt", "synthetic");
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
            using var spoofed = await UploadAsync(owner, attachments, "measurement.pdf", "synthetic");
            Assert.Equal(HttpStatusCode.BadRequest, spoofed.StatusCode);
            using var uploaded = await UploadAsync(owner, attachments, "measurement.txt", "synthetic");
            Assert.Equal(HttpStatusCode.Created, uploaded.StatusCode);
            var file = await uploaded.Content.ReadFromJsonAsync<CarAttachmentResponse>();
            var download = $"{attachments}/{file!.Id}";
            using var blocked = await anonymous.GetAsync(download);
            Assert.Equal(HttpStatusCode.Unauthorized, blocked.StatusCode);
            using var allowed = await other.GetAsync(download);
            Assert.Equal("synthetic", await allowed.Content.ReadAsStringAsync());
            Assert.Equal("attachment", allowed.Content.Headers.ContentDisposition?.DispositionType);
            using var cannotRemove = await SendAsync(other, HttpMethod.Delete, download);
            Assert.Equal(HttpStatusCode.Forbidden, cannotRemove.StatusCode);
            using var removed = await SendAsync(owner, HttpMethod.Delete, download);
            Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
            using var hidden = await owner.GetAsync(download);
            Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
            Assert.Single(Directory.GetFiles(folder));
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                foreach (var file in Directory.EnumerateFiles(folder)) File.Delete(file);
                Directory.Delete(folder);
            }
        }
    }

    [PolarisSqlServerFact]
    public async Task SqlServerAllocatesDifferentNumbersAndEnforcesRowVersionAcrossWrites()
    {
        var connection = new SqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("POLARIS_TEST_SQL_CONNECTION"))
        {
            InitialCatalog = "PolarisCAR_Test_" + Guid.NewGuid().ToString("N")
        };
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Polaris"] = connection.ConnectionString
                })).ConfigureTestServices(services => services.AddDataProtection().UseEphemeralDataProtectionProvider()));
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        try
        {
            await db.Database.MigrateAsync();
            await SeedAsync(factory);
            using var initiator = Client(factory);
            await LoginAsync(initiator, "initiator");
            var input = new CreateCarRequest("Fixture title", "Synthetic details", CarSource.InternalAudit,
                CarSeverity.High, "Fixture plant", null, null, "owner", "approver",
                DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1));
            using var first = await PostAsync(initiator, "/api/v1/cars", input);
            using var second = await PostAsync(initiator, "/api/v1/cars", input);
            Assert.Equal(HttpStatusCode.Created, first.StatusCode);
            Assert.Equal(HttpStatusCode.Created, second.StatusCode);
            var car = (await first.Content.ReadFromJsonAsync<CarResponse>(WireJson))!;
            var other = (await second.Content.ReadFromJsonAsync<CarResponse>(WireJson))!;
            Assert.NotEqual(car.CarNumber, other.CarNumber);
            Assert.Equal(8, Convert.FromBase64String(car.RowVersion).Length);
            var path = $"/api/v1/cars/{car.Id}/transitions";
            using var opened = await PostAsync(initiator, path, new CarTransitionRequest(CarStatus.Open, car.RowVersion, null));
            Assert.Equal(HttpStatusCode.OK, opened.StatusCode);
            var updated = (await opened.Content.ReadFromJsonAsync<CarResponse>(WireJson))!;
            Assert.NotEqual(car.RowVersion, updated.RowVersion);
            using var conflict = await PostAsync(initiator, path, new CarTransitionRequest(CarStatus.Open, car.RowVersion, null));
            Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);

            Assert.Equal(2, await db.CarHistory.CountAsync(row => row.CarId == car.Id));
            Assert.Equal(3, await db.NotificationOutbox.CountAsync(row => row.CarId == car.Id));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, string path, string fileName, string content)
    {
        using var multipart = new MultipartFormDataContent();
        multipart.Add(new StringContent(content), "file", fileName);
        return await SendAsync(client, HttpMethod.Post, path, multipart);
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, HttpContent? content = null)
    {
        var token = await client.GetFromJsonAsync<CsrfPayload>("/auth/csrf");
        using var request = new HttpRequestMessage(method, path) { Content = content };
        request.Headers.Add("X-XSRF-TOKEN", token!.Token);
        return await client.SendAsync(request);
    }

    private static WebApplicationFactory<Program> CreateApp(string? storage = null)
    {
        var database = Guid.NewGuid().ToString();
        return new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            if (storage is not null)
                host.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                    new Dictionary<string, string?> { ["Attachments:Root"] = storage }));
            host.ConfigureTestServices(services =>
            {
                services.AddDataProtection().UseEphemeralDataProtectionProvider();
                services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
                services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(database));
            });
        });
    }

    private static HttpClient Client(WebApplicationFactory<Program> factory) => factory.CreateClient(new()
    {
        BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
    });

    private static async Task SeedAsync(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in CarRoles.All)
            Assert.True((await roles.CreateAsync(new(role))).Succeeded);
        foreach (var (name, role) in new[]
        {
            ("owner", CarRoles.Owner), ("other", CarRoles.Owner), ("approver", CarRoles.Approver),
            ("initiator", CarRoles.Initiator), ("roleless", "")
        })
        {
            var user = new ApplicationUser { Id = name, UserName = name, Email = name + "@fixture.test", DisplayName = name };
            Assert.True((await manager.CreateAsync(user, TestPassword)).Succeeded);
            if (role.Length > 0) Assert.True((await manager.AddToRoleAsync(user, role)).Succeeded);
        }
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.CorrectiveActions.Add(new CorrectiveAction
        {
            Id = CAR, CarNumber = "CAR-2026-0001", Title = "Synthetic metal fixture", Plant = "Fixture plant",
            Description = "Test-only corrective action", Status = CarStatus.CorrectiveAction,
            CorrectiveActionPlan = "Test-only corrective action", CreatedAt = DateTimeOffset.UtcNow,
            InitiatorId = "initiator", CreatedBy = "initiator", OwnerId = "owner", ApproverId = "approver",
            RowVersion = Convert.FromBase64String(FixtureVersion)
        });
        await db.SaveChangesAsync();
    }

    private static async Task LoginAsync(HttpClient client, string user)
    {
        using var response = await PostAsync(client, "/auth/login", new LoginRequest(user, TestPassword));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith("__Host-PolarisCAR=", StringComparison.Ordinal));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body)
    {
        var token = await client.GetFromJsonAsync<CsrfPayload>("/auth/csrf");
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body, options: WireJson) };
        request.Headers.Add("X-XSRF-TOKEN", token!.Token);
        return await client.SendAsync(request);
    }

    private sealed record CsrfPayload(string Token);
}



public sealed class PolarisSqlServerFactAttribute : FactAttribute
{
    public PolarisSqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("POLARIS_TEST_SQL_CONNECTION")))
            Skip = "Set POLARIS_TEST_SQL_CONNECTION to enable the disposable SQL Server integration test.";
    }
}
