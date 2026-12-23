using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Clinical.MedicalRecords.Persistence;

/// <summary>Used only by <c>dotnet ef</c>. The real connection string is passed to the bundle at run time.</summary>
internal sealed class MedicalRecordsDesignTimeFactory : IDesignTimeDbContextFactory<MedicalRecordsDbContext>
{
    public MedicalRecordsDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<MedicalRecordsDbContext>();
        builder.ConfigureModuleDb("Host=localhost;Database=clinical;Username=clinical_migrator", MedicalRecordsDbContext.SchemaName);
        return new MedicalRecordsDbContext(builder.Options, new TenantContext());
    }
}
