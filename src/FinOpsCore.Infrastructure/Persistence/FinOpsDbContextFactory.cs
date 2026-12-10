using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FinOpsCore.Infrastructure.Persistence;

public sealed class FinOpsDbContextFactory : IDesignTimeDbContextFactory<FinOpsDbContext>
{
    public FinOpsDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<FinOpsDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=(localdb)\\MSSQLLocalDB;Database=FinOpsCore;Trusted_Connection=True;TrustServerCertificate=True;");

        return new FinOpsDbContext(optionsBuilder.Options);
    }
}
