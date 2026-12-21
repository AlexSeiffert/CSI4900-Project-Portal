using uoProjects.Models;

namespace uoProjects.Admin;

public static class Display
{
    public static string Students(Inquiry inquiry)
    {
        var members = (inquiry.Members ?? []).OrderByDescending(m => m.StudentId == inquiry.StudentId).ToList();
        if (members.Count == 0) return "Student";
        var others = members.Count - 1;
        return others == 0 ? ShortName(members[0]) : $"{ShortName(members[0])} + {others} other{(others == 1 ? "" : "s")}";
    }

    private static string ShortName(InquiryMember member)
    {
        var parts = (member.DisplayName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => member.Email ?? "Student",
            1 => parts[0],
            _ => $"{parts[0][0]}. {parts[^1]}",
        };
    }

    public static bool Accepted(Inquiry inquiry, Guid studentId) =>
        inquiry.Members?.Any(m => m.StudentId == studentId && m.Response == InquiryResponse.Accepted) == true;

    public static bool Unavailable(Inquiry inquiry, Guid? studentId = null, bool committed = false)
    {
        var members = inquiry.Members ?? [];
        if (studentId is { } id)
        {
            return !Accepted(inquiry, id) && (committed || inquiry.Status is InquiryStatus.Draft or InquiryStatus.Sent or InquiryStatus.Offered
                && members.Any(m => m.StudentId == id && m.Response == InquiryResponse.Ineligible));
        }
        return inquiry.Status == InquiryStatus.Sent && members.Count > 0
            && members.All(m => m.Response is InquiryResponse.Ineligible or InquiryResponse.Declined);
    }

    public static (string Label, string Color) Inquiry(InquiryStatus status)
    {
        return status switch
        {
            InquiryStatus.Draft => ("Draft", "var(--color-chart-neutral)"),
            InquiryStatus.Sent => ("Sent", "var(--color-stage-1)"),
            InquiryStatus.Offered => ("Offered", "var(--color-stage-1)"),
            InquiryStatus.Matched => ("Accepted", "var(--color-stage-4)"),
            _ => ("Closed", "var(--color-muted)"),
        };
    }

    public static (string Label, string Color) Stage(InquiryStatus? furthest)
    {
        return furthest switch
        {
            null => ("No inquiries", "var(--color-chart-neutral)"),
            InquiryStatus.Draft => ("Draft", "var(--color-chart-neutral)"),
            InquiryStatus.Sent => ("Sent", "var(--color-stage-1)"),
            InquiryStatus.Offered => ("Offered", "var(--color-stage-1)"),
            InquiryStatus.Matched => ("Accepted", "var(--color-stage-4)"),
            _ => ("Closed", "var(--color-muted)"),
        };
    }

    public static (string Label, string Color) Project(Project project)
    {
        return project.Taken && project.Status == ProjectStatus.Available ? ("Taken", "var(--color-mono-2)") : Project(project.Status);
    }

    public static (string Label, string Color) Project(ProjectStatus status)
    {
        return status switch
        {
            ProjectStatus.Available => ("Open", "var(--color-mono-4)"),
            ProjectStatus.Unavailable => ("Unavailable", "var(--color-mono-2)"),
            _ => ("Archived", "var(--color-chart-neutral)"),
        };
    }

    public static string Ago(DateTime time)
    {
        return DaysAgo((int)AdminData.Age(time).TotalDays);
    }

    public static string DaysAgo(int days)
    {
        return days switch
        {
            <= 0 => "Today",
            1 => "1 day ago",
            _ => $"{days} days ago",
        };
    }
}
