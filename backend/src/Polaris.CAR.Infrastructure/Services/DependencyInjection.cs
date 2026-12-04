using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polaris.CAR.Application.Interfaces;
using Polaris.CAR.Infrastructure.Identity;
using Polaris.CAR.Infrastructure.Persistence;

namespace Polaris.CAR.Infrastructure.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddCarInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(config.GetConnectionString("Polaris")));
        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<FileStorage.PrivateAttachmentStore>();
        services.AddScoped<CarOperations>();
        services.AddScoped<ICarService>(scope => scope.GetRequiredService<CarOperations>());
        services.AddScoped<ICarWorkflowService>(scope => scope.GetRequiredService<CarOperations>());
        services.AddScoped<IAuditService>(scope => scope.GetRequiredService<CarOperations>());
        services.AddScoped<IAttachmentService>(scope => scope.GetRequiredService<CarOperations>());
        services.AddScoped<IDashboardService>(scope => scope.GetRequiredService<CarOperations>());
        services.AddScoped<ICarDirectoryService>(scope => scope.GetRequiredService<CarOperations>());
        services.AddIdentity<ApplicationUser, IdentityRole>(options => options.User.RequireUniqueEmail = true)
            .AddEntityFrameworkStores<ApplicationDbContext>();
        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "__Host-PolarisCAR";
            options.Cookie.Path = "/";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = false;
            options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.Always;
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = 401;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = 403;
                return Task.CompletedTask;
            };
        });
        return services;
    }
}
