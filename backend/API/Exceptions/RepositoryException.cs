using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace API.Exceptions;

public class RepositoryException : Exception
{
    public ErrorType Type { get; }

    public RepositoryException(string operation, Exception innerException, ErrorType type)
        : base($"Repository operation '{operation}' failed.", innerException)
    {
        Type = type;
    }

    public RepositoryException(string operation, Exception innerException)
        : base($"Repository operation '{operation}' failed.", innerException)
    {
        Type = innerException switch
        {
            RepositoryException repository => repository.Type,
            OperationCanceledException => ErrorType.Cancelled,
            DbUpdateConcurrencyException => ErrorType.Conflict,
            // Unique and foreign key errors can arrive two ways: wrapped in a DbUpdateException (normal saves)
            // or as a plain PostgresException (raw SQL queries). Both are handled.
            PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
                or DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } => ErrorType.Conflict,
            PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation }
                or DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } } => ErrorType.Validation,
            PostgresException { SqlState: PostgresErrorCodes.CheckViolation }
                or DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.CheckViolation } } => ErrorType.Validation,
            PostgresException { SqlState: PostgresErrorCodes.InsufficientPrivilege }
                or DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.InsufficientPrivilege } } => ErrorType.Forbidden,
            _ => ErrorType.Unexpected
        };
    }
}
