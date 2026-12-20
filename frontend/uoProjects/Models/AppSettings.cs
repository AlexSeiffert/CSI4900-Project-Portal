namespace uoProjects.Models;

public sealed record AppSettings(int MaxGroupSize)
{
    public const int DefaultGroupSize = 3;
    public const int SmallestGroupSize = 1;
    public const int LargestGroupSize = 10;
}

public sealed record UpdateAppSettings(int MaxGroupSize);

public sealed record ProjectsChanged(int Count);
