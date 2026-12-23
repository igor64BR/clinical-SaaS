using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Clinical.Dentistry.Persistence;

/// <summary>Used only by <c>dotnet ef</c>. The real connection string is passed to the bundle at run time.</summary>
internal sealed class DentistryDesignTimeFactory : IDesignTimeDbContextFactory<DentistryDbContext>
{
    public DentistryDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<DentistryDbContext>();
        builder.ConfigureModuleDb("Host=localhost;Database=clinical;Username=clinical_migrator", DentistryDbContext.SchemaName);
        return new DentistryDbContext(builder.Options, new TenantContext());
    }
}
