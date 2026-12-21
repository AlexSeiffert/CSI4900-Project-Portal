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
        Type = DatabaseErrors.Classify(innerException);
    }
}
