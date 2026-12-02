namespace Clinical.DevSeed;

/// <summary>Seeds the sample data of one module. Each module registers its own seeder with an explicit order.</summary>
public interface IDevSeeder
{
    string Name { get; }

    /// <summary>Lower runs first. Organizations is 100; modules depending on it use higher values.</summary>
    int Order { get; }

    Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken);
}
