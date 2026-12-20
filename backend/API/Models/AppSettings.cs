namespace API.Models;

public class AppSettings
{
    public const int DefaultGroupSize = 3;
    public const int SmallestGroupSize = 1;
    public const int LargestGroupSize = 10;

    public int Id { get; set; } = 1;

    public int MaxGroupSize { get; set; } = DefaultGroupSize;

    public DateTime UpdatedAt { get; set; }
}
