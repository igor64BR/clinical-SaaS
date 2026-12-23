using Clinical.IntegrationTests.Support;
using Clinical.Scheduling.Appointments;
using Clinical.Scheduling.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.IntegrationTests.MedicalRecords;

[Collection(ApiTestGroup.Name)]
public sealed class AppointmentDirectoryTests(ApiFixture api) : MedicalRecordsTestBase(api)
{
    private async Task<T> AskAsync<T>(Func<IAppointmentDirectory, Task<T>> ask)
    {
        await using var scope = Api.Services.CreateAsyncScope();
        return await ask(scope.ServiceProvider.GetRequiredService<IAppointmentDirectory>());
    }

    [Fact]
    public async Task Live_appointment_counts_only_in_its_unit_and_tenant()
    {
        var (scene, appointment) = await NewScopedSceneAsync();
        var otherUnit = Database.UnitsOfA[1];

        Assert.True(await AskAsync(d => d.HasAppointmentInUnitsAsync(TenantA, scene.PatientId, [scene.Unit], Ct)));
        Assert.True(await AskAsync(d => d.HasAppointmentInUnitsAsync(TenantA, scene.PatientId, [otherUnit, scene.Unit], Ct)));
        Assert.False(await AskAsync(d => d.HasAppointmentInUnitsAsync(TenantA, scene.PatientId, [otherUnit], Ct)));
        Assert.False(await AskAsync(d => d.HasAppointmentInUnitsAsync(TenantA, scene.PatientId, [], Ct)));
        Assert.False(await AskAsync(d => d.HasAppointmentInUnitsAsync(TenantB, scene.PatientId, [scene.Unit], Ct)));
        Assert.False(await AskAsync(d => d.HasAppointmentInUnitsAsync(TenantA, Guid.NewGuid(), [scene.Unit], Ct)));
        Assert.True(await AskAsync(d => d.IsLiveAppointmentOfPatientAsync(TenantA, appointment.Id, scene.PatientId, scene.Unit, Ct)));
        Assert.False(await AskAsync(d => d.IsLiveAppointmentOfPatientAsync(TenantB, appointment.Id, scene.PatientId, scene.Unit, Ct)));
        Assert.False(await AskAsync(d => d.IsLiveAppointmentOfPatientAsync(TenantA, appointment.Id, Guid.NewGuid(), scene.Unit, Ct)));
    }

    [Theory]
    [InlineData("clinic")]
    [InlineData("patient")]
    public async Task Cancelled_only_appointment_answers_false(string cancelledBy)
    {
        var (scene, appointment) = await NewScopedSceneAsync();
        (await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{appointment.Id}/cancel", new CancelRequest(cancelledBy, "test"))).EnsureSuccessStatusCode();

        Assert.False(await AskAsync(d => d.HasAppointmentInUnitsAsync(TenantA, scene.PatientId, [scene.Unit], Ct)));
        Assert.False(await AskAsync(d => d.IsLiveAppointmentOfPatientAsync(TenantA, appointment.Id, scene.PatientId, scene.Unit, Ct)));
    }
}
