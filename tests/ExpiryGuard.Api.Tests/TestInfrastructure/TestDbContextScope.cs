namespace ExpiryGuard.Api.Tests.TestInfrastructure;

public sealed class TestDbContextScope : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    public TestDbContextScope()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ExpiryGuardDbContext>()
            .UseSqlite(_connection)
            .Options;

        DbContext = new ExpiryGuardDbContext(options);
        DbContext.Database.EnsureCreated();
    }

    public ExpiryGuardDbContext DbContext { get; }

    public async ValueTask DisposeAsync()
    {
        await DbContext.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
