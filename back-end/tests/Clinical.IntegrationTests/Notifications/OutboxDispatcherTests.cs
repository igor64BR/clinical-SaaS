using Clinical.IntegrationTests.Support;
using Clinical.Notifications.Contracts;

namespace Clinical.IntegrationTests.Notifications;

/// <summary>The dispatcher drives the real outbox as <c>clinical_app</c>, with a recording e-mail port.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class OutboxDispatcherTests(ApiFixture api) : NotificationsTestBase(api)
{
    private static DateTimeOffset InTwoWeeks => DateTimeOffset.UtcNow.AddDays(14);

    [Fact]
    public async Task Due_message_is_sent_once_to_the_patient_address_and_marked_sent()
    {
        var (scene, email) = await NewSceneWithMailAsync();
        await EnqueueAsync(TenantA, Created(scene.PatientId, scene.Unit, scene.Clinician.UserId, InTwoWeeks));

        await DispatchAsync();
        await DispatchAsync();

        var mail = Assert.Single(Emails.To(email));
        Assert.Equal("Sua consulta foi agendada", mail.Subject);
        Assert.Equal("sent", Assert.Single(await RowsAsync(scene.PatientId)).Status);
    }

    [Fact]
    public async Task Failure_retries_with_exponential_backoff_and_goes_dead_after_five_attempts()
    {
        var (scene, email) = await NewSceneWithMailAsync();
        await EnqueueAsync(TenantA, Created(scene.PatientId, scene.Unit, scene.Clinician.UserId, InTwoWeeks));
        var clock = new TestClock();
        Emails.Fail = true;
        try
        {
            var gaps = new List<TimeSpan>();
            for (var attempt = 1; attempt <= 5; attempt++)
            {
                await DispatcherAt(clock).RunOnceAsync(Ct);
                var row = Assert.Single(await RowsAsync(scene.PatientId));
                Assert.Equal(attempt, row.Attempts);
                if (attempt < 5)
                {
                    Assert.Equal("pending", row.Status);
                    gaps.Add(row.NextAttemptAt - clock.GetUtcNow());
                }

                clock.Offset += TimeSpan.FromMinutes(10);
            }

            var dead = Assert.Single(await RowsAsync(scene.PatientId));
            Assert.Equal("dead", dead.Status);
            Assert.Equal(nameof(InvalidOperationException), dead.LastError);
            Assert.DoesNotContain(email, dead.LastError!, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(4, gaps.Count);
            Assert.True(gaps[0] < gaps[1] && gaps[1] < gaps[2] && gaps[2] < gaps[3], "Backoff must grow on every attempt.");

            await DispatcherAt(clock).RunOnceAsync(Ct);
            Assert.Equal(5, Assert.Single(await RowsAsync(scene.PatientId)).Attempts);
        }
        finally
        {
            Emails.Fail = false;
        }

        Assert.Empty(Emails.To(email));
    }

    [Fact]
    public async Task Backoff_doubles_from_the_base_delay()
    {
        var (scene, _) = await NewSceneWithMailAsync();
        await EnqueueAsync(TenantA, Created(scene.PatientId, scene.Unit, scene.Clinician.UserId, InTwoWeeks));
        var clock = new TestClock();
        Emails.Fail = true;
        try
        {
            await DispatcherAt(clock).RunOnceAsync(Ct);
            var first = Assert.Single(await RowsAsync(scene.PatientId));
            clock.Offset += TimeSpan.FromMinutes(5);
            await DispatcherAt(clock).RunOnceAsync(Ct);
            var second = Assert.Single(await RowsAsync(scene.PatientId));

            var firstDelay = first.NextAttemptAt - DateTimeOffset.UtcNow;
            Assert.InRange(firstDelay, TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(31));
            var secondDelay = second.NextAttemptAt - (DateTimeOffset.UtcNow + TimeSpan.FromMinutes(5));
            Assert.InRange(secondDelay, TimeSpan.FromSeconds(50), TimeSpan.FromSeconds(61));
        }
        finally
        {
            Emails.Fail = false;
        }
    }

    [Fact]
    public async Task Message_waits_for_deliver_after()
    {
        var (scene, email) = await NewSceneWithMailAsync();
        await EnqueueAsync(TenantA, Created(scene.PatientId, scene.Unit, scene.Clinician.UserId, InTwoWeeks, deliverAfter: DateTimeOffset.UtcNow.AddHours(3)));

        await DispatchAsync();
        Assert.Empty(Emails.To(email));
        Assert.Equal("pending", Assert.Single(await RowsAsync(scene.PatientId)).Status);

        await DispatchAsync(ahead: TimeSpan.FromHours(3.5));
        Assert.Single(Emails.To(email));
    }

    [Fact]
    public async Task Discarded_message_is_never_delivered()
    {
        var (scene, email) = await NewSceneWithMailAsync();
        var key = $"reminder:{Guid.NewGuid()}:24h";
        await EnqueueAsync(TenantA, Created(scene.PatientId, scene.Unit, scene.Clinician.UserId, InTwoWeeks, dedupKey: key));

        var discarded = await DiscardAsync(TenantA, key);
        await DispatchAsync(ahead: TimeSpan.FromHours(1));

        Assert.Equal(1, discarded);
        Assert.Empty(Emails.To(email));
        Assert.Equal("discarded", Assert.Single(await RowsAsync(scene.PatientId)).Status);
    }

    [Fact]
    public async Task A_pending_message_with_the_same_dedup_key_is_not_duplicated()
    {
        var (scene, email) = await NewSceneWithMailAsync();
        var key = $"reminder:{Guid.NewGuid()}:2h";
        var message = Created(scene.PatientId, scene.Unit, scene.Clinician.UserId, InTwoWeeks, dedupKey: key);

        await EnqueueAsync(TenantA, message);
        await EnqueueAsync(TenantA, message);
        await DispatchAsync();

        Assert.Single(await RowsAsync(scene.PatientId));
        Assert.Single(Emails.To(email));
    }

    [Fact]
    public async Task Concurrent_replicas_deliver_each_message_at_most_once()
    {
        var (scene, email) = await NewSceneWithMailAsync();
        await EnqueueAsync(TenantA, Created(scene.PatientId, scene.Unit, scene.Clinician.UserId, InTwoWeeks));

        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => DispatchAsync()));

        Assert.Single(Emails.To(email));
    }

    [Fact]
    public async Task Patient_without_address_gets_no_mail_but_the_message_is_still_completed()
    {
        var scene = await NewSceneAsync();
        await ClearEmailAsync(scene.PatientId);
        await EnqueueAsync(TenantA, Created(scene.PatientId, scene.Unit, scene.Clinician.UserId, InTwoWeeks));

        await DispatchAsync();

        Assert.Equal("sent", Assert.Single(await RowsAsync(scene.PatientId)).Status);
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM notifications.user_notifications WHERE outbox_id IN (SELECT id FROM notifications.outbox_messages WHERE patient_id = @p)", ("p", scene.PatientId)));
    }

    [Fact]
    public async Task Linked_account_gets_a_history_entry_and_no_clinical_text()
    {
        var (scene, _) = await NewSceneWithMailAsync();
        await LinkAccountAsync(scene.PatientId, scene.Secretary.UserId);
        await EnqueueAsync(TenantA, Created(scene.PatientId, scene.Unit, scene.Clinician.UserId, InTwoWeeks));

        await DispatchAsync();

        var title = await ScalarAsync<string>("SELECT title FROM notifications.user_notifications WHERE user_id = @u", ("u", scene.Secretary.UserId));
        Assert.Equal("Consulta agendada", title);
    }
}
