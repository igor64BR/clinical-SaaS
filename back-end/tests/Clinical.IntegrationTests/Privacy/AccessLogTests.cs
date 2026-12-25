using System.Net;
using System.Text.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Patients.Privacy;

namespace Clinical.IntegrationTests.Privacy;

/// <summary>Access log visible to the data subject (task 4.2).</summary>
[Collection(ApiTestGroup.Name)]
public sealed class AccessLogTests(ApiFixture api) : PrivacyTestBase(api)
{
    private async Task InsertClinicalEventAsync(Guid tenant, Guid patientId, Guid userId, string resource, string action)
    {
        await ExecAsync(
            "INSERT INTO audit.clinical_access_events (id, tenant_id, user_id, unit_id, patient_id, resource, action, occurred_at) VALUES (gen_random_uuid(), @t, @u, @unit, @p, @r, @a, now())",
            ("t", tenant), ("u", userId), ("unit", UnitOf(tenant)), ("p", patientId), ("r", resource), ("a", action));
    }

    private async Task<AccessLogPage> LogAsync(Subject subject, string query = "") =>
        await ReadAsync<AccessLogPage>(await Client.SendAsync(HttpMethod.Get, $"/api/me/privacy/access-log{query}", subject.Token));

    [Fact]
    public async Task Clinician_read_shows_when_where_role_and_name_without_clinical_content()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        var (clinicianId, _) = await NewUserAsync(false, (TenantA, UnitOf(TenantA), TeamRole.Clinician));
        await ExecAsync("UPDATE identity.users SET full_name = 'Dra. Camila Rocha' WHERE id = @id", ("id", clinicianId));
        await InsertEvolutionAsync(TenantA, subject.PatientId, "Never in the log");
        await InsertClinicalEventAsync(TenantA, subject.PatientId, clinicianId, "medical-record", "read");

        var page = await LogAsync(subject);

        var item = Assert.Single(page.Items, i => i.ProfessionalName == "Dra. Camila Rocha");
        Assert.Equal(("clinician", "clinical", "medical-record", "read", UnitOf(TenantA)), (item.Role, item.Kind, item.Resource, item.Action, item.UnitId));
        Assert.False(string.IsNullOrEmpty(item.UnitName));
        var raw = await (await Client.SendAsync(HttpMethod.Get, "/api/me/privacy/access-log", subject.Token)).Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("Never in the log", raw);
        using var json = JsonDocument.Parse(raw);
        Assert.Equal(["action", "kind", "occurredAt", "professionalName", "resource", "role", "unitId", "unitName"], json.RootElement.GetProperty("items")[0].EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Registry_writes_by_the_desk_show_up_and_denied_attempts_do_not()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        var (clinicianId, _) = await NewUserAsync(false, (TenantA, UnitOf(TenantA), TeamRole.Clinician));
        await InsertClinicalEventAsync(TenantA, subject.PatientId, clinicianId, "medical-record", "denied");

        var page = await LogAsync(subject);

        Assert.Contains(page.Items, i => i is { Kind: "registry", Action: "created" });
        Assert.Contains(page.Items, i => i is { Kind: "registry", Action: "account_link_requested", Role: "secretary" });
        Assert.Contains(page.Items, i => i is { Kind: "registry", Action: "account_linked", Role: "patient" });
        Assert.DoesNotContain(page.Items, i => i.Action == "denied");
    }

    [Fact]
    public async Task Log_is_paginated_newest_first()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        var (clinicianId, _) = await NewUserAsync(false, (TenantA, UnitOf(TenantA), TeamRole.Clinician));
        for (var i = 0; i < 3; i++)
        {
            await InsertClinicalEventAsync(TenantA, subject.PatientId, clinicianId, "medical-record", "read");
        }

        var first = await LogAsync(subject, "?page=1&pageSize=2");
        var second = await LogAsync(subject, "?page=2&pageSize=2");

        Assert.Equal(2, first.Items.Count);
        Assert.True(first.Total >= 5); // created, account_linked and 3 reads.
        Assert.Equal(first.Total, second.Total);
        Assert.True(first.Items[0].OccurredAt >= first.Items[1].OccurredAt);
        Assert.True(first.Items[1].OccurredAt >= second.Items[0].OccurredAt);
    }

    [Fact]
    public async Task Log_is_isolated_between_tenants()
    {
        var subjectA = await NewLinkedSubjectAsync(TenantA);
        var subjectB = await NewLinkedSubjectAsync(TenantB);
        var (clinicianB, _) = await NewUserAsync(false, (TenantB, UnitOf(TenantB), TeamRole.Clinician));
        await InsertClinicalEventAsync(TenantB, subjectB.PatientId, clinicianB, "medical-record", "read");

        var logA = await LogAsync(subjectA);
        var logB = await LogAsync(subjectB);

        Assert.DoesNotContain(logA.Items, i => i.Resource == "medical-record");
        Assert.Contains(logB.Items, i => i.Resource == "medical-record");
        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Get, $"/api/me/privacy/access-log?patientId={subjectB.PatientId}", subjectA.Token)).StatusCode);
    }
}
