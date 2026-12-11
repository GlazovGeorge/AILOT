namespace Market.Infrastructure.Tests.Persistence;

/// <summary>
/// xUnit creates a fresh instance per <c>[Fact]</c>, so <see cref="InitializeAsync"/> cleans the
/// database before every test method in a class derived from this base — see
/// <see cref="DatabaseCleaner"/>.
/// </summary>
public abstract class InfrastructureTestBase : IAsyncLifetime
{
    public Task InitializeAsync() => DatabaseCleaner.CleanAsync();

    public Task DisposeAsync() => Task.CompletedTask;
}
