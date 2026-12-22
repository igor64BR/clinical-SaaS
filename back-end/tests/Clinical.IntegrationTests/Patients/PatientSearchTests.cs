using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Patients;

[Collection(ApiTestGroup.Name)]
public sealed class PatientSearchTests(ApiFixture api) : PatientsTestBase(api)
{
    [Fact]
    public async Task Search_by_cpf_in_any_format_finds_exactly_that_patient()
    {
        var token = await TokenAsync(TeamRole.Secretary);
        var created = await CreateOkAsync(token, AdultRequest("Cpf Finder"));
        await CreateOkAsync(token, AdultRequest("Cpf Other"));
        var formatted = $"{created.Cpf[..3]}.{created.Cpf[3..6]}.{created.Cpf[6..9]}-{created.Cpf[9..]}";

        var page = await SearchAsync(token, formatted);

        Assert.Equal([created.Id], page.Items.Select(item => item.Id));
    }

    [Fact]
    public async Task Search_by_mobile_finds_the_patient_in_any_format()
    {
        var token = await TokenAsync(TeamRole.Clinician);
        var mobile = NewMobile();
        var created = await CreateOkAsync(token, AdultRequest("Mobile Finder", mobile: mobile));
        var local = mobile[3..];

        var byE164 = await SearchAsync(token, mobile);
        var byLocal = await SearchAsync(token, local);

        Assert.Contains(created.Id, byE164.Items.Select(item => item.Id));
        Assert.Contains(created.Id, byLocal.Items.Select(item => item.Id));
    }

    [Fact]
    public async Task Search_by_name_ignores_accents_and_case_and_matches_partials()
    {
        var token = await TokenAsync(TeamRole.Secretary);
        var created = await CreateOkAsync(token, AdultRequest("João Conceição Zanzibar"));

        var page = await SearchAsync(token, "joao concei");
        var upper = await SearchAsync(token, "ZANZIBAR");

        Assert.Contains(created.Id, page.Items.Select(item => item.Id));
        Assert.Contains(created.Id, upper.Items.Select(item => item.Id));
    }

    [Fact]
    public async Task Search_treats_like_wildcards_literally()
    {
        var token = await TokenAsync(TeamRole.Secretary);
        await CreateOkAsync(token, AdultRequest("Wildcard Target"));

        var page = await SearchAsync(token, "%");

        Assert.Empty(page.Items);
    }

    [Fact]
    public async Task Search_is_paginated_with_at_most_twenty_items()
    {
        var token = await TokenAsync(TeamRole.Secretary);
        for (var i = 0; i < 23; i++)
        {
            await CreateOkAsync(token, AdultRequest($"Paginated Pessoa {i:D2}"));
        }

        var first = await SearchAsync(token, "paginated pessoa");
        var second = await Client.SendAsync(HttpMethod.Get, "/api/patients?q=paginated%20pessoa&page=2", token);
        var secondPage = await System.Net.Http.Json.HttpContentJsonExtensions.ReadFromJsonAsync<Clinical.Patients.Registry.PatientPage>(second.Content, Ct);

        Assert.Equal(20, first.Items.Count);
        Assert.Equal(23, first.Total);
        Assert.Equal(3, secondPage!.Items.Count);
        Assert.Empty(first.Items.Select(item => item.Id).Intersect(secondPage.Items.Select(item => item.Id)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Empty_query_answers_400(string query)
    {
        var token = await TokenAsync(TeamRole.Secretary);

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/patients?q={query}", token);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Search_never_returns_patients_of_another_org()
    {
        var other = await CreateOkAsync(await TokenAsync(TeamRole.Secretary, TenantB), AdultRequest("Foreign Zanzibar Person"));

        var page = await SearchAsync(await TokenAsync(TeamRole.Secretary, TenantA), "foreign zanzibar");

        Assert.DoesNotContain(other.Id, page.Items.Select(item => item.Id));
    }
}
