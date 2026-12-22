using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SocialService.Infrastructure.Persistence;

internal sealed class SocialDbContextFactory : IDesignTimeDbContextFactory<SocialDbContext>
{
    private const string ConnectionStringVariable = "ConnectionStrings__SocialDatabase";

    private const string ModelOnlyConnectionString =
        "Server=localhost;Port=5435;Database=peaker_social";

    public SocialDbContext CreateDbContext(string[] args)
    {
        DbContextOptions<SocialDbContext> options = new DbContextOptionsBuilder<SocialDbContext>()
            .UseNpgsql(ResolveConnectionString())
            .Options;

        return new SocialDbContext(options);
    }

    private static string ResolveConnectionString()
    {
        string? configured = Environment.GetEnvironmentVariable(ConnectionStringVariable);

        return string.IsNullOrWhiteSpace(configured)
            ? ModelOnlyConnectionString
            : configured;
    }
}
