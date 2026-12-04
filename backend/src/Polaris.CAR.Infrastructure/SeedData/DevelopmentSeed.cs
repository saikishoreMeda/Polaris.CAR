using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualBasic.FileIO;
using Polaris.CAR.Domain.Constants;
using Polaris.CAR.Domain.Entities;
using Polaris.CAR.Domain.Enums;
using Polaris.CAR.Infrastructure.Identity;
using Polaris.CAR.Infrastructure.Persistence;

namespace Polaris.CAR.Infrastructure.SeedData;

public static class DevelopmentSeed
{
    public static async Task RunAsync(IServiceProvider services, IConfiguration config)
    {
        var password = config["Demo:Password"] ?? throw new InvalidOperationException("Set Demo:Password in development user secrets.");
        var path = config["Demo:CsvPath"] ?? Path.Combine(AppContext.BaseDirectory, "car-seed.csv");
        var rows = ReadRows(path);
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var db = services.GetRequiredService<ApplicationDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        foreach (var role in CarRoles.All)
            if (!await roles.RoleExistsAsync(role))
                Verify(await roles.CreateAsync(new IdentityRole(role)));

        var accounts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (column, role) in new[] { (8, CarRoles.Initiator), (9, CarRoles.Owner), (10, CarRoles.Approver) })
        {
            foreach (var email in rows.Select(row => row[column]).Where(email => email.Length > 0).Distinct())
            {
                var user = await users.FindByNameAsync(email);
                if (user is null)
                {
                    user = new ApplicationUser { UserName = email, Email = email, DisplayName = email.Split('@')[0] };
                    Verify(await users.CreateAsync(user, password));
                }
                if (!await users.IsInRoleAsync(user, role))
                    Verify(await users.AddToRoleAsync(user, role));
                accounts[email] = user.Id;
            }
        }

        string? Account(string alias) => alias.Length == 0 ? null : accounts[alias];
        foreach (var row in rows)
        {
            if (await db.CorrectiveActions.AnyAsync(car => car.CarNumber == row[0]))
                continue;

            var car = new CorrectiveAction
            {
                Id = Guid.NewGuid(), CarNumber = row[0], Title = row[1], Description = row[2],
                Source = Enum.Parse<CarSource>(row[3].Replace(" ", "")), Severity = Enum.Parse<CarSeverity>(row[4]),
                Plant = row[5], Line = Optional(row[6]), PartNumber = Optional(row[7]),
                InitiatorId = accounts[row[8]], CreatedBy = accounts[row[8]], OwnerId = Account(row[9]),
                ApproverId = Account(row[10]), DueDate = row[11].Length == 0 ? null : DateOnly.ParseExact(row[11], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                ContainmentAction = Optional(row[12]), RootCause = Optional(row[13]), CorrectiveActionPlan = Optional(row[14]),
                VerificationNotes = Optional(row[15]), Status = Enum.Parse<CarStatus>(row[16]),
                CreatedAt = ParseUtc(row[17]), ClosedAt = row[18].Length == 0 ? null : ParseUtc(row[18]),
                CancellationComment = Optional(row[19])
            };
            db.CorrectiveActions.Add(car);
            db.CarHistory.Add(new CarHistory
            {
                Id = Guid.NewGuid(), CarId = car.Id, ActorId = car.InitiatorId,
                OccurredAt = car.CreatedAt, EventType = "DemoImported", NewValue = car.Status.ToString()
            });
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static List<string[]> ReadRows(string path)
    {
        using var csv = new TextFieldParser(path);
        csv.SetDelimiters(",");
        var header = csv.ReadFields();
        const string expected = "Number,Title,Description,Source,Severity,Plant,Line,PartNumber,Initiator,Owner,Approver,DueDate,ContainmentAction,RootCause,CorrectiveActionPlan,VerificationNotes,Status,CreatedAt,ClosedAt,CancellationComment";
        if (header is null || string.Join(',', header) != expected)
            throw new InvalidDataException("Unexpected demo CSV headers.");

        var rows = new List<string[]>();
        while (!csv.EndOfData)
        {
            var row = csv.ReadFields();
            if (row is null || row.Length != header.Length || !IsDemoNumber(row[0]) ||
                row[8].Length == 0 || row[8..11].Any(value => value.Length > 0 && !value.EndsWith("@acme.test", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("Invalid synthetic CAR row.");
            rows.Add(row);
        }
        if (rows.Select(row => row[0]).Distinct(StringComparer.OrdinalIgnoreCase).Count() != rows.Count)
            throw new InvalidDataException("Duplicate CAR number in demo CSV.");
        return rows;
    }

    private static bool IsDemoNumber(string value) =>
        System.Text.RegularExpressions.Regex.IsMatch(value, @"^CAR-[0-9]{4}-[0-9]{4}\z") &&
        int.Parse(value.AsSpan(9), CultureInfo.InvariantCulture) is > 0 and < 1001;

    private static string? Optional(string value) => value.Length == 0 ? null : value;
    private static DateTimeOffset ParseUtc(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);

    private static void Verify(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(error => error.Code)));
    }
}
