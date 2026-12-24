using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Clinical.Platform.Persistence;

/// <summary>Used only by <c>dotnet ef</c>. The real connection string is passed to the bundle at run time.</summary>
internal sealed class PlatformDesignTimeFactory : IDesignTimeDbContextFactory<PlatformDbContext>
{
    public PlatformDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<PlatformDbContext>();
        builder.ConfigureModuleDb("Host=localhost;Database=clinical;Username=clinical_migrator", PlatformDbContext.SchemaName);
        return new PlatformDbContext(builder.Options, new TenantContext());
    }
}
