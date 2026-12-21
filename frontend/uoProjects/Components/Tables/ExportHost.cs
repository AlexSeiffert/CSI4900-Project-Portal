namespace uoProjects.Components;

public sealed record EmailColumn<TItem>(string Title, Func<TItem, string?> Value);

/// <summary>
/// Supplies a table's export metadata and generates exports for the requested row scope.
/// </summary>
public interface IExportSource
{
    /// <summary>
    /// Gets the table label shown in the export menu.
    /// </summary>
    /// <value>The human-readable export source name.</value>
    string Name { get; }

    /// <summary>
    /// Gets whether the source is temporarily unavailable for export.
    /// </summary>
    /// <value>Whether exporting is blocked, for example during loading or a mutation.</value>
    bool Disabled { get; }

    /// <summary>
    /// Gets the total number of rows matching the current filters.
    /// </summary>
    /// <value>The filtered row count, including matching rows outside the displayed page.</value>
    int FilteredCount { get; }

    /// <summary>
    /// Gets the unfiltered row count when the source supports an all-data export.
    /// </summary>
    /// <value>The total row count, or <see langword="null"/> when no all-data scope is exposed.</value>
    int? AllCount { get; }

    /// <summary>
    /// Gets whether the source offers optional email columns.
    /// </summary>
    /// <value>Whether the export menu should offer the email-address opt-in.</value>
    bool HasEmails { get; }

    /// <summary>
    /// Exports the requested rows, fetching additional pages when the source requires them.
    /// </summary>
    /// <param name="format">The output format: csv, excel, json, or pdf.</param>
    /// <param name="scope">The row scope: filter for the current selection, or all for the unfiltered dataset.</param>
    /// <param name="includeEmails">Whether to include optional email columns when the source provides them.</param>
    /// <returns>A task that completes when the export has been handed to the browser for download.</returns>
    /// <exception cref="System.InvalidOperationException">The rows needed for the export could not be loaded.</exception>
    /// <exception cref="Microsoft.JSInterop.JSException">The browser cannot generate or download the export.</exception>
    /// <exception cref="System.OperationCanceledException">The source is disposed while export rows are being fetched.</exception>
    Task ExportAsync(string format, string scope, bool includeEmails);
}

public sealed class ExportHost
{
    private readonly List<IExportSource> sources = [];

    public IReadOnlyList<IExportSource> Sources => sources;
    public event Action? Changed;

    public void Add(IExportSource source)
    {
        sources.Add(source);
        Changed?.Invoke();
    }

    public void Remove(IExportSource source)
    {
        if (sources.Remove(source))
        {
            Changed?.Invoke();
        }
    }

    public void Refresh()
    {
        Changed?.Invoke();
    }
}
