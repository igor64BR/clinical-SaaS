using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Clinical.Notifications.Persistence;

/// <summary>Used only by <c>dotnet ef</c>. The real connection string is passed to the bundle at run time.</summary>
internal sealed class NotificationsDesignTimeFactory : IDesignTimeDbContextFactory<NotificationsDbContext>
{
    public NotificationsDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<NotificationsDbContext>();
        builder.ConfigureModuleDb("Host=localhost;Database=clinical;Username=clinical_migrator", NotificationsDbContext.SchemaName);
        return new NotificationsDbContext(builder.Options, new TenantContext());
    }
}
