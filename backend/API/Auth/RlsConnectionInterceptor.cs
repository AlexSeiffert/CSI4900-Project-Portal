using System.Data.Common;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace API.Auth;

// Needs a direct or session-mode connection (port 5432): a transaction-mode pooler (port 6543)
// shares connections between requests, so the user's identity would be lost.
public class RlsConnectionInterceptor(IHttpContextAccessor accessor) : DbConnectionInterceptor
{
    private const string Sql = "select set_config('role', 'authenticated', false), set_config('request.jwt.claims', @claims, false)";

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        if (CreateCommand(connection) is { } command)
        {
            using (command)
            {
                command.ExecuteNonQuery();
            }
        }
    }

    public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        if (CreateCommand(connection) is { } command)
        {
            await using (command)
            {
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
        }
    }

    private NpgsqlCommand? CreateCommand(DbConnection connection)
    {
        var claims = BuildClaimsJson(accessor.HttpContext?.User);
        if (claims == null || connection is not NpgsqlConnection npgsql)
        {
            return null;
        }
        var command = npgsql.CreateCommand();
        command.CommandText = Sql;
        command.Parameters.AddWithValue("claims", claims);
        return command;
    }

    internal static string? BuildClaimsJson(System.Security.Claims.ClaimsPrincipal? user)
    {
        if (user?.Identity?.IsAuthenticated != true || user.GetUserId() is not { } id)
        {
            return null;
        }
        var claims = new Dictionary<string, string>
        {
            [ClaimsPrincipalExtensions.SubjectClaim] = id.ToString(),
            ["role"] = "authenticated"
        };
        foreach (var name in new[] { "email", ClaimsPrincipalExtensions.UserRoleClaim })
        {
            if (user.FindFirst(name)?.Value is { Length: > 0 } value)
            {
                claims[name] = value;
            }
        }
        return JsonSerializer.Serialize(claims);
    }
}
