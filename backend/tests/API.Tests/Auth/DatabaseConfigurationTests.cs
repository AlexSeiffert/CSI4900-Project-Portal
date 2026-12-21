using API.Models.Data;

namespace API.Tests.Auth;

public class DatabaseConfigurationTests
{
    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void InMemoryIsRejectedOutsideDevelopmentAndTesting(string environment)
    {
        Assert.Throws<InvalidOperationException>(() => DatabaseConfiguration.IsInMemory("InMemory", environment));
        Assert.False(DatabaseConfiguration.IsInMemory("Postgres", environment));
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Testing")]
    public void InMemoryRemainsAvailableForDevelopmentAndTests(string environment) =>
        Assert.True(DatabaseConfiguration.IsInMemory("InMemory", environment));
}
