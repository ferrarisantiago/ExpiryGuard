using ExpiryGuard.Api.Tests.TestInfrastructure;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace ExpiryGuard.Api.Tests.TestInfrastructure;

[CollectionDefinition(Name)]
public sealed class TestApiCollection : ICollectionFixture<TestWebApplicationFactory>
{
    public const string Name = "api";
}
