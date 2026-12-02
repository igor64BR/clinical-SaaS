namespace Clinical.IntegrationTests.Support;

/// <summary>
/// Reusable tenant isolation assertions for any future endpoint or query (D-89).
/// The caller supplies delegates that act as a user of the given tenant.
/// </summary>
public static class TenantIsolationAssertions
{
    /// <summary>Tenant A lists only its own ids; none of tenant B's ids leak.</summary>
    public static async Task AssertReadIsolatedAsync(
        Func<Guid, Task<IReadOnlyCollection<Guid>>> listAs,
        Guid tenantA,
        IReadOnlyCollection<Guid> idsOfA,
        Guid tenantB,
        IReadOnlyCollection<Guid> idsOfB)
    {
        var seenByA = await listAs(tenantA);
        var seenByB = await listAs(tenantB);

        Assert.Equal(idsOfA.Order(), seenByA.Order());
        Assert.Equal(idsOfB.Order(), seenByB.Order());
        Assert.Empty(seenByA.Intersect(idsOfB));
        Assert.Empty(seenByB.Intersect(idsOfA));
    }

    /// <summary>Tenant A is rejected when writing a row that belongs to tenant B.</summary>
    public static async Task AssertWriteRejectedAsync(Func<Task> writeAsTenantAForTenantB)
    {
        var exception = await Record.ExceptionAsync(writeAsTenantAForTenantB);

        Assert.NotNull(exception);
    }
}
