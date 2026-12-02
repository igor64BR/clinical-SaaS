using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Clinical.Audit.Persistence;

/// <summary>Used only by <c>dotnet ef</c>. The real connection string is passed to the bundle at run time.</summary>
internal sealed class AuditDesignTimeFactory : IDesignTimeDbContextFactory<AuditDbContext>
{
    public AuditDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<AuditDbContext>();
        builder.ConfigureModuleDb("Host=localhost;Database=clinical;Username=clinical_migrator", AuditDbContext.SchemaName);
        return new AuditDbContext(builder.Options, new TenantContext());
    }
}
