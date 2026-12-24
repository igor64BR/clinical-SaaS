using Clinical.Audit;
using Clinical.Catalog;
using Clinical.Dentistry;
using Clinical.Identity;
using Clinical.Indicators;
using Clinical.MedicalRecords;
using Clinical.Notifications;
using Clinical.Organizations;
using Clinical.Patients;
using Clinical.Payments;
using Clinical.Platform;
using Clinical.PublicSearch;
using Clinical.Scheduling;

namespace Clinical.Api;

internal static class ModuleRegistration
{
    public static IServiceCollection AddModules(this IServiceCollection services, IConfiguration configuration) =>
        services
            .AddIdentityModule()
            .AddOrganizationsModule()
            .AddPatientsModule()
            .AddCatalogModule()
            .AddSchedulingModule()
            .AddPaymentsModule()
            .AddNotificationsModule(configuration)
            .AddMedicalRecordsModule()
            .AddDentistryModule()
            .AddIndicatorsModule()
            .AddAuditModule()
            .AddPlatformModule()
            .AddPublicSearchModule();
}
