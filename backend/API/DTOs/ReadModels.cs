using API.Models;

namespace API.DTOs;

/// <summary>
/// A page of display rows with the filtered total and available filter-count metadata.
/// </summary>
/// <remarks>
/// Returned by the administrator student, supervisor, inquiry, project, and saved-project list endpoints
/// under /api/v1/admin. The frontend uses it for table navigation and paged exports.
/// </remarks>
/// <typeparam name="T">The display-row DTO contained in the page.</typeparam>
public sealed record ReadPage<T>(List<T> Items, int Total, Dictionary<string, int> Counts);

/// <summary>
/// A project catalogue page with the matching total and available topic-filter options.
/// </summary>
/// <remarks>
/// Returned by GET /api/v1/projects/catalogue for project browsing by authenticated users and scoped
/// supervisor project lists.
/// </remarks>
public sealed record CataloguePage(List<CatalogueRow> Items, int Total, List<Topic> Topics);

/// <summary>
/// A catalogue project summary paired with its supervisor's display name and caller bookmark flag.
/// </summary>
/// <remarks>
/// Included in CataloguePage responses so project browsing does not need to download the supervisor
/// directory.
/// </remarks>
public sealed record CatalogueRow(Project Project, string SupervisorName, bool Saved = false);

/// <summary>
/// A compact administrator student row with progress, inquiry count, and last activity.
/// </summary>
/// <remarks>
/// Returned in pages from GET /api/v1/admin/students for the Students table, its progress filters, and
/// exports.
/// </remarks>
public sealed class StudentRow
{
    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = "";
    public InquiryStatus? Stage { get; set; }
    public int InquiryCount { get; set; }
    public DateTime? LastActivity { get; set; }
}

/// <summary>
/// A compact administrator supervisor row with availability, workload, and match-rate statistics.
/// </summary>
/// <remarks>
/// Returned in pages from GET /api/v1/admin/supervisors for the Supervisors table, exports, and
/// searchable project-owner selection.
/// </remarks>
public sealed class SupervisorRow
{
    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = "";
    public string ContactEmail { get; set; } = "";
    public bool AcceptingInquiries { get; set; }
    public int ProjectCount { get; set; }
    public int InquiryCount { get; set; }
    public int StaleCount { get; set; }
    public double? MatchRate { get; set; }
}

/// <summary>
/// An inquiry paired with the student, supervisor, and project display fields needed by admin tables.
/// </summary>
/// <remarks>
/// Returned by GET /api/v1/admin/inquiries for paged inquiry tables scoped to a student, supervisor, or
/// project and for their exports.
/// </remarks>
public sealed record AdminInquiryRow(Inquiry Inquiry, string StudentName, string SupervisorName, string SupervisorEmail, string? ProjectTitle);

/// <summary>
/// A project display row with its supervisor name, inquiry and bookmark counts, and student inquiry
/// indicator.
/// </summary>
/// <remarks>
/// Returned by GET /api/v1/admin/projects and /api/v1/admin/saved-projects for related-project tables and
/// exports. Inquired is meaningful when a student scope is supplied.
/// </remarks>
public sealed record AdminProjectRow(Project Project, string SupervisorName, int InquiryCount, int SaveCount, bool Inquired = false);

/// <summary>
/// An administrator detail payload containing the selected record, topic options, and summary statistics.
/// </summary>
/// <remarks>
/// Returned by GET /api/v1/admin/{kind}/{id} for student, supervisor, and project editors. A project
/// payload also contains its owner; related tables are fetched separately in pages.
/// </remarks>
public sealed record AdminRecord(Student? Student, Supervisor? Supervisor, Project? Project, List<Topic> Topics,
    int InquiryCount, int SaveCount, double? MatchRate, InquiryStatus? Stage);

/// <summary>
/// The number of inquiries in one workflow status.
/// </summary>
/// <remarks>
/// Nested in weekly inquiry, supervisor workload, and topic insight responses to supply chart series
/// without transferring individual inquiries.
/// </remarks>
public sealed record StatusCount(InquiryStatus Status, int Count);

/// <summary>
/// Inquiry status counts for one rolling seven-day bucket.
/// </summary>
/// <remarks>
/// Nested in InquiryInsight for the last eight weeks; Week zero represents the most recent bucket and
/// larger values represent older buckets.
/// </remarks>
public sealed record WeekCounts(int Week, List<StatusCount> Counts);

/// <summary>
/// A project's identity, title, inquiry count, and bookmark count for a popularity ranking.
/// </summary>
/// <remarks>
/// Nested in ProjectInsight from GET /api/v1/admin/insights/projects for the ten most popular
/// non-archived projects.
/// </remarks>
public sealed record RankedProject(Guid Id, string Title, int Inquiries, int Saves);

/// <summary>
/// A supervisor display name and inquiry counts grouped by status.
/// </summary>
/// <remarks>
/// Nested in SupervisorInsight from GET /api/v1/admin/insights/supervisors for the ten busiest
/// supervisors.
/// </remarks>
public sealed record RankedSupervisor(string Name, List<StatusCount> Counts);

/// <summary>
/// Inquiry status counts associated with one topic on non-archived projects.
/// </summary>
/// <remarks>
/// Nested in TopicInsight from GET /api/v1/admin/insights/topics for topic demand and outcome charts.
/// </remarks>
public sealed record TopicCounts(string Name, List<StatusCount> Counts);

/// <summary>
/// Dashboard student, inquiry, and project totals with a UTC generation timestamp.
/// </summary>
/// <remarks>
/// Returned by GET /api/v1/admin/summary for the admin overview cards and student progress bar.
/// </remarks>
public sealed record DashboardSummary(DateTime GeneratedAt, int Students, int Matched, int NotStarted, int Sent, int Closed,
    int Stale, int Inquiries, int MatchedInquiries, int OpenInquiries, int OpenProjects);

/// <summary>
/// Overall inquiry outcomes and eight rolling weeks of status counts.
/// </summary>
/// <remarks>
/// Returned by GET /api/v1/admin/insights/inquiries for the inquiry outcome flow and weekly volume chart.
/// </remarks>
public sealed record InquiryInsight(int Total, int Matched, int Closed, int Open, List<WeekCounts> Weeks);

/// <summary>
/// Popularity rankings and status counts for non-archived projects.
/// </summary>
/// <remarks>
/// Returned by GET /api/v1/admin/insights/projects for the popular-project chart and project-status
/// distribution.
/// </remarks>
public sealed record ProjectInsight(List<RankedProject> Popular, Dictionary<ProjectStatus, int> Statuses);

/// <summary>
/// Supervisor workload rankings and match-rate buckets for supervisors accepting inquiries.
/// </summary>
/// <remarks>
/// Returned by GET /api/v1/admin/insights/supervisors for the workload and match-rate charts.
/// </remarks>
public sealed record SupervisorInsight(List<RankedSupervisor> Busiest, List<int> MatchRateBuckets, int Accepting);

/// <summary>
/// Topic-level inquiry demand and outcomes across non-archived projects.
/// </summary>
/// <remarks>
/// Returned by GET /api/v1/admin/insights/topics for the topic demand and outcome charts.
/// </remarks>
public sealed record TopicInsight(List<TopicCounts> Topics);
