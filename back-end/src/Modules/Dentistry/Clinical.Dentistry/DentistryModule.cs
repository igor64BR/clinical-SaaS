using Clinical.Dentistry.Anamnesis;
using Clinical.Dentistry.Odontogram;
using Clinical.Dentistry.Persistence;
using Clinical.Dentistry.Procedures;
using Clinical.Dentistry.Treatment;
using Clinical.MedicalRecords.Contracts;
using Clinical.SharedKernel.Modules;
using Clinical.SharedKernel.Persistence;
using Clinical.SharedKernel.Privacy;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clinical.Dentistry;

/// <summary>ODO module.</summary>
public static class DentistryModule
{
    public static IServiceCollection AddDentistryModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("ODO", IsSpecialty: true));
        services.AddSingleton<IAnamnesisTemplate, DentistryAnamnesisTemplate>();
        services.AddModuleDbContext<DentistryDbContext>(DentistryDbContext.SchemaName);
        services.AddScoped<IPatientDataSource, DentistryDataSource>();
        services.TryAddSingleton(TimeProvider.System);
        return services;
    }

    public static IEndpointRouteBuilder MapDentistryEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapProcedureEndpoints().MapOdontogramEndpoints().MapOdontogramDraftEndpoints().MapTreatmentPlanEndpoints();
}
