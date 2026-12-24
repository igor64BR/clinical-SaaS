using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Clinical.Payments.Persistence;

/// <summary>Used only by <c>dotnet ef</c>. The real connection string is passed to the bundle at run time.</summary>
internal sealed class PaymentsDesignTimeFactory : IDesignTimeDbContextFactory<PaymentsDbContext>
{
    public PaymentsDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<PaymentsDbContext>();
        builder.ConfigureModuleDb("Host=localhost;Database=clinical;Username=clinical_migrator", PaymentsDbContext.SchemaName);
        return new PaymentsDbContext(builder.Options, new TenantContext());
    }
}
