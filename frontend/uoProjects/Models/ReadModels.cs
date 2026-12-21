namespace uoProjects.Models;

public sealed record ReadPage<T>(List<T> Items, int Total, Dictionary<string, int> Counts);
public sealed record CataloguePage(List<CatalogueRow> Items, int Total, List<Topic> Topics);
public sealed record CatalogueRow(Project Project, string SupervisorName, bool Saved = false);
public sealed class StudentRow
{
    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = "";
    public InquiryStatus? Stage { get; set; }
    public int InquiryCount { get; set; }
    public DateTime? LastActivity { get; set; }
}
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
public sealed record AdminInquiryRow(Inquiry Inquiry, string StudentName, string SupervisorName, string SupervisorEmail, string? ProjectTitle);
public sealed record AdminProjectRow(Project Project, string SupervisorName, int InquiryCount, int SaveCount, bool Inquired = false);
public sealed record AdminRecord(Student? Student, Supervisor? Supervisor, Project? Project, List<Topic> Topics,
    int InquiryCount, int SaveCount, double? MatchRate, InquiryStatus? Stage);
public sealed record StatusCount(InquiryStatus Status, int Count);
public sealed record WeekCounts(int Week, List<StatusCount> Counts);
public sealed record RankedProject(Guid Id, string Title, int Inquiries, int Saves);
public sealed record RankedSupervisor(string Name, List<StatusCount> Counts);
public sealed record TopicCounts(string Name, List<StatusCount> Counts);
public sealed record DashboardSummary(DateTime GeneratedAt, int Students, int Matched, int NotStarted, int Sent, int Closed,
    int Stale, int Inquiries, int MatchedInquiries, int OpenInquiries, int OpenProjects);
public sealed record InquiryInsight(int Total, int Matched, int Closed, int Open, List<WeekCounts> Weeks);
public sealed record ProjectInsight(List<RankedProject> Popular, Dictionary<ProjectStatus, int> Statuses);
public sealed record SupervisorInsight(List<RankedSupervisor> Busiest, List<int> MatchRateBuckets, int Accepting);
public sealed record TopicInsight(List<TopicCounts> Topics);
