using FinOpsCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinOpsCore.IntegrationTests;

public sealed class MigrationModelConsistencyTests
{
    [Fact]
    public void FinOpsDbContext_HasNoPendingModelChanges()
    {
        var factory = new FinOpsDbContextFactory();
        using var db = factory.CreateDbContext([]);

        Assert.False(db.Database.HasPendingModelChanges());
    }
}
