using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Patients.Contracts;
using Clinical.Scheduling.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.IntegrationTests.Scheduling;

[Collection(ApiTestGroup.Name)]
public sealed class DirectoryTests(ApiFixture api) : SchedulingTestBase(api)
{
    private async Task<T> WithAsync<T, TService>(Func<TService, Task<T>> action)
        where TService : notnull
    {
        await using var scope = Api.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    [Fact]
    public async Task Membership_directory_answers_per_tenant_unit_and_role()
    {
        var (clinician, _) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Clinician));

        Assert.True(await WithAsync<bool, IMembershipDirectory>(d => d.HasRoleAsync(TenantA, Database.UnitsOfA[0], clinician, TeamRole.Clinician, Ct)));
        Assert.False(await WithAsync<bool, IMembershipDirectory>(d => d.HasRoleAsync(TenantA, Database.UnitsOfA[0], clinician, TeamRole.Admin, Ct)));
        Assert.False(await WithAsync<bool, IMembershipDirectory>(d => d.HasRoleAsync(TenantA, Database.UnitsOfA[1], clinician, TeamRole.Clinician, Ct)));
        Assert.False(await WithAsync<bool, IMembershipDirectory>(d => d.HasRoleAsync(TenantB, Database.UnitsOfA[0], clinician, TeamRole.Clinician, Ct)));
        Assert.False(await WithAsync<bool, IMembershipDirectory>(d => d.HasRoleAsync(TenantA, Database.UnitsOfA[0], Guid.NewGuid(), TeamRole.Clinician, Ct)));
    }

    [Fact]
    public async Task Patient_directory_returns_registry_contact_only_for_the_own_tenant()
    {
        var scene = await NewSceneAsync();

        var own = await WithAsync<IReadOnlyList<PatientContact>, IPatientDirectory>(d => d.FindAsync(TenantA, [scene.PatientId, Guid.NewGuid()], Ct));
        var foreign = await WithAsync<IReadOnlyList<PatientContact>, IPatientDirectory>(d => d.FindAsync(TenantB, [scene.PatientId], Ct));
        var none = await WithAsync<IReadOnlyList<PatientContact>, IPatientDirectory>(d => d.FindAsync(TenantA, [], Ct));

        var contact = Assert.Single(own);
        Assert.Equal(("Maria Souza", true), (contact.FullName, contact.Mobile!.StartsWith("+55", StringComparison.Ordinal)));
        Assert.Empty(foreign);
        Assert.Empty(none);
    }

    [Fact]
    public async Task Appointment_directory_finds_an_appointment_only_inside_its_tenant()
    {
        var scene = await NewSceneAsync();
        var appointment = await BookOkAsync(scene.Secretary.Token, scene, At(Next(DayOfWeek.Tuesday), 9));

        var own = await WithAsync<AppointmentSummary?, IAppointmentDirectory>(d => d.FindAsync(TenantA, appointment.Id, Ct));
        var foreign = await WithAsync<AppointmentSummary?, IAppointmentDirectory>(d => d.FindAsync(TenantB, appointment.Id, Ct));
        var unknown = await WithAsync<AppointmentSummary?, IAppointmentDirectory>(d => d.FindAsync(TenantA, Guid.NewGuid(), Ct));

        Assert.Equal((scene.Unit, scene.PatientId, scene.ServiceId, false), (own!.UnitId, own.PatientId, own.ServiceId, own.IsCancelledOrExpired));
        Assert.Equal("AwaitingConfirmation", own.Status);
        Assert.Null(foreign);
        Assert.Null(unknown);
    }
}
