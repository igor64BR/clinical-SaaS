using Clinical.IntegrationTests.Support;
using Clinical.MedicalRecords.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.IntegrationTests.Dentistry;

[Collection(ApiTestGroup.Name)]
public sealed class EvolutionDirectoryTests(ApiFixture api) : DentistryTestBase(api)
{
    private async Task<bool> AskAsync(Guid tenant, Guid evolution, Guid patient, Guid author)
    {
        await using var scope = Api.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IEvolutionDirectory>().BelongsToAsync(tenant, evolution, patient, author, Ct);
    }

    [Fact]
    public async Task Answers_true_only_for_the_same_tenant_patient_and_author()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var evolution = await EvolutionOkAsync(scene.Clinician.Token, scene);

        Assert.True(await AskAsync(TenantA, evolution.Id, scene.PatientId, scene.Clinician.UserId));
        Assert.False(await AskAsync(TenantB, evolution.Id, scene.PatientId, scene.Clinician.UserId));
        Assert.False(await AskAsync(TenantA, evolution.Id, Guid.NewGuid(), scene.Clinician.UserId));
        Assert.False(await AskAsync(TenantA, evolution.Id, scene.PatientId, Guid.NewGuid()));
        Assert.False(await AskAsync(TenantA, Guid.NewGuid(), scene.PatientId, scene.Clinician.UserId));
    }
}
