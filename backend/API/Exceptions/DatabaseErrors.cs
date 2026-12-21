using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace API.Exceptions;

internal static class DatabaseErrors
{
    public static ErrorType Classify(Exception exception) => exception switch
    {
        RepositoryException repository => repository.Type,
        OperationCanceledException => ErrorType.Cancelled,
        DbUpdateConcurrencyException => ErrorType.Conflict,
        PostgresException postgres => postgres.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => ErrorType.Conflict,
            PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.CheckViolation
                or PostgresErrorCodes.NotNullViolation => ErrorType.Validation,
            PostgresErrorCodes.InsufficientPrivilege => ErrorType.Forbidden,
            _ => ErrorType.Unexpected
        },
        DbUpdateException { InnerException: { } inner } => Classify(inner),
        _ => ErrorType.Unexpected
    };
}
