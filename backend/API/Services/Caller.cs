namespace API.Services;

public readonly record struct Caller(Guid Id, bool IsAdmin = false);
