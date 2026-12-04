using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Polaris.CAR.Application.Interfaces;
using Polaris.CAR.Domain.Constants;
using Polaris.CAR.API.Extensions;
using Polaris.CAR.API.Middleware;
using Polaris.CAR.Infrastructure.Services;
using Polaris.CAR.Infrastructure.SeedData;

var seed = args is ["--seed-demo"];
var builder = WebApplication.CreateBuilder(seed ? [] : args);
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<CarConcurrencyExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCarInfrastructure(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder()
    .RequireAuthenticatedUser().RequireRole(CarRoles.All).Build());
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
    .AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

var app = builder.Build();
if (seed)
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Demo bootstrap requires Development.");
    await using var scope = app.Services.CreateAsyncScope();
    await DevelopmentSeed.RunAsync(scope.ServiceProvider, app.Configuration);
    return;
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();
app.Run();

public partial class Program;


