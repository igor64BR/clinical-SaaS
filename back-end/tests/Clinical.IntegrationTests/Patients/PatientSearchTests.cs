using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Patients.Registry;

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
    public async Task Search_is_paginated_by_cursor_with_twenty_items_by_default()
    {
        var token = await TokenAsync(TeamRole.Secretary);
        for (var i = 0; i < 23; i++)
        {
            await CreateOkAsync(token, AdultRequest($"Paginated Pessoa {i:D2}"));
        }

        var first = await SearchAsync(token, "paginated pessoa");
        var second = await PageAsync(token, $"/api/patients?q=paginated%20pessoa&cursor={first.NextCursor}");

        Assert.Equal(20, first.Items.Count);
        Assert.NotNull(first.NextCursor);
        Assert.Equal(3, second.Items.Count);
        Assert.Null(second.NextCursor);
        Assert.Empty(first.Items.Select(item => item.Id).Intersect(second.Items.Select(item => item.Id)));
    }

    [Fact]
    public async Task Empty_query_lists_most_recent_first_and_walks_to_the_end()
    {
        var token = await TokenAsync(TeamRole.Secretary);
        var older = await CreateOkAsync(token, AdultRequest("Recent Older"));
        var newer = await CreateOkAsync(token, AdultRequest("Recent Newer"));

        var top = await PageAsync(token, "/api/patients?pageSize=2");
        Assert.Equal([newer.Id, older.Id], top.Items.Select(item => item.Id));

        var update = new PatientUpdateRequest("Recent Older Updated", null, older.BirthDate, null, older.Mobile, null);
        Assert.Equal(System.Net.HttpStatusCode.OK, (await Client.SendAsync(HttpMethod.Put, $"/api/patients/{older.Id}", token, update)).StatusCode);

        var seen = new List<Guid>();
        string? cursor = null;
        var pages = 0;
        do
        {
            var page = await PageAsync(token, "/api/patients?q=&pageSize=50" + (cursor is null ? string.Empty : $"&cursor={cursor}"));
            Assert.True(page.Items.Count <= 50);
            seen.AddRange(page.Items.Select(item => item.Id));
            cursor = page.NextCursor;
            pages++;
        }
        while (cursor is not null && pages < 200);

        Assert.Equal(older.Id, seen[0]);
        Assert.Equal(newer.Id, seen[1]);
        Assert.Equal(seen.Count, seen.Distinct().Count());
        Assert.Null(cursor);
    }

    [Theory]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=51")]
    [InlineData("cursor=not-a-cursor")]
    [InlineData("q=ana&cursor=bm90fGE")]
    public async Task Invalid_page_size_or_cursor_answers_400(string query)
    {
        var token = await TokenAsync(TeamRole.Secretary);

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/patients?{query}", token);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Empty_query_never_lists_patients_of_another_org()
    {
        var other = await CreateOkAsync(await TokenAsync(TeamRole.Secretary, TenantB), AdultRequest("Foreign Listed Person"));
        var tokenA = await TokenAsync(TeamRole.Secretary, TenantA);
        await CreateOkAsync(tokenA, AdultRequest("Own Listed Person"));

        var page = await PageAsync(tokenA, "/api/patients?pageSize=50");

        Assert.NotEmpty(page.Items);
        Assert.DoesNotContain(other.Id, page.Items.Select(item => item.Id));
    }

    private async Task<Clinical.Patients.Registry.PatientPage> PageAsync(string token, string url)
    {
        var response = await Client.SendAsync(HttpMethod.Get, url, token);
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        return (await System.Net.Http.Json.HttpContentJsonExtensions.ReadFromJsonAsync<Clinical.Patients.Registry.PatientPage>(response.Content, Ct))!;
    }

    [Fact]
    public async Task Search_never_returns_patients_of_another_org()
    {
        var other = await CreateOkAsync(await TokenAsync(TeamRole.Secretary, TenantB), AdultRequest("Foreign Zanzibar Person"));

        var page = await SearchAsync(await TokenAsync(TeamRole.Secretary, TenantA), "foreign zanzibar");

        Assert.DoesNotContain(other.Id, page.Items.Select(item => item.Id));
    }
}
