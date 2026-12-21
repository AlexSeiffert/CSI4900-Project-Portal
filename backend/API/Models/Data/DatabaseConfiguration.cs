namespace API.Models.Data;

internal static class DatabaseConfiguration
{
    public static bool IsInMemory(string provider, string environment)
    {
        var inMemory = provider.Equals("InMemory", StringComparison.OrdinalIgnoreCase);
        if (!inMemory && !provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Database:Provider must be InMemory or Postgres.");
        }

        if (inMemory && !environment.Equals("Development", StringComparison.OrdinalIgnoreCase)
            && !environment.Equals("Testing", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The InMemory database is only supported in Development and Testing.");
        }

        return inMemory;
    }
}
