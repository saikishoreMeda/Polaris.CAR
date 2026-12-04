using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Polaris.CAR.Infrastructure.Persistence;

namespace Polaris.CAR.IntegrationTests;

public class DatabaseModelTests
{
    [Fact]
    public void ConfiguresRowVersionAndAuditForeignKey()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=ModelOnly;Integrated Security=True")
            .Options;
        using var db = new ApplicationDbContext(options);
        var car = db.CorrectiveActions.EntityType;
        var version = car.FindProperty("RowVersion")!;

        Assert.True(version.IsConcurrencyToken);
        Assert.Equal(ValueGenerated.OnAddOrUpdate, version.ValueGenerated);
        Assert.Contains(car.GetIndexes(), index => index.IsUnique && index.Properties.Single().Name == "CarNumber");
        Assert.All(db.CarHistory.EntityType.GetForeignKeys(), key => Assert.Equal(DeleteBehavior.NoAction, key.DeleteBehavior));
        Assert.Contains(db.NotificationOutbox.EntityType.GetIndexes(),
            index => index.IsUnique && index.Properties.Single().Name == "DeduplicationKey");
    }
}
