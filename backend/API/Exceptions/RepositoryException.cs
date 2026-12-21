namespace API.Exceptions;

// Wraps any error from the database layer and decides what kind of error it is (the Type),
// which later becomes the HTTP status code (see ApiExceptionHandler).
public class RepositoryException : Exception
{
    public ErrorType Type { get; }

    // Use this when the caller already knows the error type.
    public RepositoryException(string operation, Exception innerException, ErrorType type)
        : base($"Repository operation '{operation}' failed.", innerException)
    {
        Type = type;
    }

    // Works out the error type from the original exception.
    public RepositoryException(string operation, Exception innerException)
        : base($"Repository operation '{operation}' failed.", innerException)
    {
        Type = DatabaseErrors.Classify(innerException);
    }
}
