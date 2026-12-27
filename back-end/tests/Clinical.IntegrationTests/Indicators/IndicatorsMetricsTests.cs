using System.Net;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Scheduling;

namespace Clinical.IntegrationTests.Indicators;

[Collection(ApiTestGroup.Name)]
public sealed class IndicatorsMetricsTests(ApiFixture api) : IndicatorsTestBase(api)
{
    [Fact]
    public async Task Clinician_sees_counts_occupancy_own_revenue_and_the_previous_period()
    {
        var scene = await NewSceneAsync();
        var day = FarTuesday();
        var monday = day.AddDays(-1);
        await SeedAsync(scene, day, 9, 0, AppointmentStatus.Completed, paidCents: 10_000);
        var refunded = await SeedAsync(scene, day, 9, 30, AppointmentStatus.Completed, paidCents: 6_000);
        var charge = await ChargeOkAsync(scene.Secretary.Token, refunded);
        (await RefundAsync(scene.Secretary.Token, charge.Payments[0].Id, 1_000)).EnsureSuccessStatusCode();
        await SeedAsync(scene, day, 10, 0, AppointmentStatus.CancelledByPatient);
        await SeedAsync(scene, day, 10, 30, AppointmentStatus.CancelledByClinic);
        await SeedAsync(scene, day, 11, 0, AppointmentStatus.NoShow);
        await SeedAsync(scene, day, 11, 30, AppointmentStatus.Confirmed);
        await SeedAsync(scene, monday, 9, 0, AppointmentStatus.Completed, paidCents: 4_000);

        var result = await IndicatorsOkAsync(scene.Clinician.Token, Custom(day, day.AddDays(1), $"&clinicianUserId={scene.Clinician.UserId}"));

        Assert.Equal("clinician", result.Role);
        Assert.Equal((day, day.AddDays(1)), (result.Current.From, result.Current.To));
        Assert.Equal((monday.AddDays(-1), monday), (result.Previous.From, result.Previous.To));
        var current = result.Current;
        Assert.False(current.Suppressed);
        Assert.Equal((6, 2, 1, 1, 1), (current.Scheduled, current.Completed, current.CancelledByPatient, current.CancelledByClinic, current.NoShows));
        Assert.Equal(4, current.NewPatients);
        Assert.Equal(15_000L, current.RevenueCents);
        Assert.Equal(7_500L, current.AverageTicketCents);
        // 6 half hours booked, minus the 2 cancelled ones, against 2 days of 480 minutes (Tuesday and Wednesday).
        Assert.Equal(Math.Round(4 * 30m * 100 / 960, 1), current.OccupancyPercent);
        Assert.Equal((1, 1, 4_000L, 4_000L), (result.Previous.Scheduled, result.Previous.Completed, result.Previous.RevenueCents, result.Previous.AverageTicketCents));
    }

    [Fact]
    public async Task Patient_is_new_only_in_the_period_of_the_first_live_appointment()
    {
        var scene = await NewSceneAsync();
        var day = FarTuesday();
        var patient = await NewPatientAsync(scene);
        await SeedAsync(scene, day.AddDays(-1), 9, 0, AppointmentStatus.Completed, patient: patient);
        await SeedAsync(scene, day, 9, 0, AppointmentStatus.Confirmed, patient: patient);

        var result = await IndicatorsOkAsync(scene.Clinician.Token, Custom(day, day, $"&clinicianUserId={scene.Clinician.UserId}"));

        Assert.Equal((1, 0), (result.Current.Scheduled, result.Current.NewPatients));
        Assert.Equal(1, result.Previous.NewPatients);
    }

    [Fact]
    public async Task Secretary_gets_counts_but_no_revenue_or_ticket()
    {
        var scene = await NewSceneAsync();
        var day = FarTuesday();
        await SeedAsync(scene, day, 9, 0, AppointmentStatus.Completed, paidCents: 10_000);

        var result = await IndicatorsOkAsync(scene.Secretary.Token, Custom(day, day, $"&clinicianUserId={scene.Clinician.UserId}"));

        Assert.Equal("secretary", result.Role);
        Assert.Equal((1, 1), (result.Current.Scheduled, result.Current.Completed));
        Assert.Null(result.Current.RevenueCents);
        Assert.Null(result.Current.AverageTicketCents);
        Assert.False(result.Current.Suppressed);
    }

    [Fact]
    public async Task Clinician_revenue_covers_only_own_appointments_while_counts_cover_the_unit()
    {
        var scene = await NewSceneAsync();
        var other = await SecondClinicianAsync(scene, TenantA);
        var day = FarTuesday();
        await SeedAsync(scene, day, 9, 0, AppointmentStatus.Completed, paidCents: 10_000);
        await SeedAsync(scene, day, 9, 0, AppointmentStatus.Completed, paidCents: 7_000, clinician: other.UserId);
        for (var i = 0; i < 3; i++)
        {
            await SeedAsync(scene, day, 9 + ((i + 1) / 2), ((i + 1) % 2) * 30, AppointmentStatus.Confirmed);
        }

        var url = Custom(day, day, $"&serviceId={scene.ServiceId}");

        var own = await IndicatorsOkAsync(scene.Clinician.Token, url);
        var admin = await IndicatorsOkAsync(scene.Admin.Token, Custom(day, day));

        Assert.Equal((2, 10_000L, 10_000L), (own.Current.Completed, own.Current.RevenueCents, own.Current.AverageTicketCents));
        Assert.Equal("admin", admin.Role);
        Assert.Equal((2, 17_000L, 8_500L), (admin.Current.Completed, admin.Current.RevenueCents, admin.Current.AverageTicketCents));
    }

    [Fact]
    public async Task Service_filter_counts_only_that_service()
    {
        var scene = await NewSceneAsync();
        var day = FarTuesday();
        await SeedAsync(scene, day, 9, 0, AppointmentStatus.Confirmed);
        var otherScene = await NewSceneAsync();
        await SeedAsync(otherScene, day, 9, 0, AppointmentStatus.Confirmed);

        var result = await IndicatorsOkAsync(scene.Secretary.Token, Custom(day, day, $"&serviceId={scene.ServiceId}"));

        Assert.Equal(1, result.Current.Scheduled);
    }

    [Fact]
    public async Task Admin_filtered_view_hides_a_period_with_four_patients_and_shows_it_with_five()
    {
        var scene = await NewSceneAsync();
        var day = FarTuesday();
        for (var i = 0; i < 4; i++)
        {
            await SeedAsync(scene, day, 9 + (i / 2), (i % 2) * 30, AppointmentStatus.Completed, paidCents: 1_000);
        }

        var url = Custom(day, day, $"&serviceId={scene.ServiceId}");
        var hidden = await IndicatorsOkAsync(scene.Admin.Token, url);

        Assert.True(hidden.Current.Suppressed);
        Assert.Null(hidden.Current.Scheduled);
        Assert.Null(hidden.Current.Completed);
        Assert.Null(hidden.Current.OccupancyPercent);
        Assert.Null(hidden.Current.RevenueCents);
        Assert.Null(hidden.Current.NewPatients);
        Assert.True(hidden.Previous.Suppressed);

        await SeedAsync(scene, day, 11, 0, AppointmentStatus.Completed, paidCents: 1_000);
        var shown = await IndicatorsOkAsync(scene.Admin.Token, url);

        Assert.False(shown.Current.Suppressed);
        Assert.Equal((5, 5, 5_000L), (shown.Current.Scheduled, shown.Current.Completed, shown.Current.RevenueCents));
    }

    [Fact]
    public async Task Same_patient_booked_five_times_counts_once_for_the_threshold()
    {
        var scene = await NewSceneAsync();
        var day = FarTuesday();
        var patient = await NewPatientAsync(scene);
        for (var i = 0; i < 5; i++)
        {
            await SeedAsync(scene, day, 9 + (i / 2), (i % 2) * 30, AppointmentStatus.Confirmed, patient: patient);
        }

        var result = await IndicatorsOkAsync(scene.Admin.Token, Custom(day, day, $"&clinicianUserId={scene.Clinician.UserId}"));

        Assert.True(result.Current.Suppressed);
    }

    [Fact]
    public async Task Clinician_and_secretary_views_are_never_suppressed()
    {
        var scene = await NewSceneAsync();
        var day = FarTuesday();
        await SeedAsync(scene, day, 9, 0, AppointmentStatus.Confirmed);

        var clinician = await IndicatorsOkAsync(scene.Clinician.Token, Custom(day, day, $"&serviceId={scene.ServiceId}"));
        var secretary = await IndicatorsOkAsync(scene.Secretary.Token, Custom(day, day, $"&serviceId={scene.ServiceId}"));

        Assert.All(new[] { clinician, secretary }, r => Assert.False(r.Current.Suppressed));
        Assert.Equal(1, clinician.Current.Scheduled);
        Assert.Equal(1, secretary.Current.Scheduled);
    }

    [Fact]
    public async Task Admin_view_without_filter_is_also_hidden_below_five_patients()
    {
        var scene = await NewSceneAsync();
        var day = FarTuesday();
        await SeedAsync(scene, day, 9, 0, AppointmentStatus.Completed, paidCents: 1_000);

        var admin = await IndicatorsOkAsync(scene.Admin.Token, Custom(day, day));

        Assert.True(admin.Current.Suppressed);
        Assert.Null(admin.Current.RevenueCents);
    }

    [Fact]
    public async Task Admin_filtered_view_is_hidden_when_the_rest_of_the_unit_has_fewer_than_five_patients()
    {
        var scene = await NewSceneAsync();
        var second = await SecondClinicianAsync(scene, scene.Tenant);
        var day = FarTuesday();
        for (var i = 0; i < 5; i++)
        {
            await SeedAsync(scene, day, 9 + (i / 2), (i % 2) * 30, AppointmentStatus.Completed);
        }

        await SeedAsync(scene, day, 9, 0, AppointmentStatus.Completed, clinician: second.UserId);

        var first = await IndicatorsOkAsync(scene.Admin.Token, Custom(day, day, $"&clinicianUserId={scene.Clinician.UserId}"));
        var combined = await IndicatorsOkAsync(scene.Admin.Token, Custom(day, day, $"&clinicianUserId={second.UserId}&serviceId={scene.ServiceId}"));

        Assert.True(first.Current.Suppressed);
        Assert.True(combined.Current.Suppressed);
    }

    [Fact]
    public async Task Admin_combined_filter_is_hidden_when_it_differs_from_a_single_filter_by_fewer_than_five_patients()
    {
        var scene = await NewSceneAsync();
        var second = await SecondClinicianAsync(scene, scene.Tenant);
        var day = FarTuesday();
        var otherService = Guid.NewGuid();
        for (var i = 0; i < 8; i++)
        {
            var id = await SeedAsync(scene, day, 8 + (i / 2) + (i >= 6 ? 3 : 0), (i % 2) * 30, AppointmentStatus.Completed);
            if (i < 3)
            {
                await MoveToServiceAsync(id, otherService);
            }
        }

        for (var i = 0; i < 5; i++)
        {
            var id = await SeedAsync(scene, day, 14 + (i / 2), (i % 2) * 30, AppointmentStatus.Completed, clinician: second.UserId);
            await MoveToServiceAsync(id, otherService);
        }

        var single = await IndicatorsOkAsync(scene.Admin.Token, Custom(day, day, $"&serviceId={scene.ServiceId}"));
        var combined = await IndicatorsOkAsync(scene.Admin.Token, Custom(day, day, $"&clinicianUserId={scene.Clinician.UserId}&serviceId={scene.ServiceId}"));

        Assert.False(single.Current.Suppressed);
        Assert.True(combined.Current.Suppressed);
    }

    private async Task MoveToServiceAsync(Guid appointment, Guid service) =>
        Assert.Equal(1L, await ScalarAsync<long>(
            "WITH changed AS (UPDATE scheduling.appointments SET service_id = @s WHERE id = @i RETURNING 1) SELECT count(*) FROM changed",
            ("s", service),
            ("i", appointment)));

    [Fact]
    public async Task Unknown_clinician_or_service_ids_give_empty_numbers_without_an_error()
    {
        var scene = await NewSceneAsync();
        var day = FarTuesday();
        await SeedAsync(scene, day, 9, 0, AppointmentStatus.Confirmed);

        var clinician = await IndicatorsOkAsync(scene.Secretary.Token, Custom(day, day, $"&clinicianUserId={Guid.NewGuid()}"));
        var service = await IndicatorsOkAsync(scene.Admin.Token, Custom(day, day, $"&serviceId={Guid.NewGuid()}"));

        Assert.Equal(0, clinician.Current.Scheduled);
        Assert.True(service.Current.Suppressed);
    }

    [Fact]
    public async Task Month_period_returns_the_calendar_month_of_the_reference_and_the_month_before()
    {
        var scene = await NewSceneAsync();

        var result = await IndicatorsOkAsync(scene.Admin.Token, $"{Url}?period=month&reference=2027-03-15");

        Assert.Equal((new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 31)), (result.Current.From, result.Current.To));
        Assert.Equal((new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 28)), (result.Previous.From, result.Previous.To));
        Assert.Equal("month", result.Period);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?period=decade")]
    [InlineData("?period=custom")]
    [InlineData("?period=custom&from=2027-01-01")]
    [InlineData("?period=custom&from=2027-02-01&to=2027-01-01")]
    [InlineData("?period=custom&from=2027-01-01&to=2028-01-02")]
    public async Task Bad_period_input_gives_400(string query)
    {
        var token = await TokenAsync(TeamRole.Admin);

        var response = await Client.SendAsync(HttpMethod.Get, Url + query, token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Custom_period_of_exactly_366_days_is_accepted()
    {
        var token = await TokenAsync(TeamRole.Admin);

        var response = await Client.SendAsync(HttpMethod.Get, $"{Url}?period=custom&from=2027-01-01&to=2028-01-01", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
