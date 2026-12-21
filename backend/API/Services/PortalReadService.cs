using API.DTOs.Mapping;
using API.DTOs.Request;
using API.Exceptions;
using API.Models;
using API.Models.Data;
using Microsoft.EntityFrameworkCore;
using D = API.DTOs;

namespace API.Services;

public sealed class PortalReadService(ApplicationDbContext db)
{
    private IQueryable<D.StudentRow> StudentRows() => db.Students.AsNoTracking().Select(s => new D.StudentRow
    {
        UserId = s.UserId,
        DisplayName = s.DisplayName,
        InquiryCount = db.Inquiries.Count(i => i.Members.Any(m => m.StudentId == s.UserId) || (i.StudentId == s.UserId && !i.Members.Any())),
        LastActivity = db.Inquiries.Where(i => i.Members.Any(m => m.StudentId == s.UserId) || (i.StudentId == s.UserId && !i.Members.Any())).Select(i => (DateTime?)i.UpdatedAt).Max(),
        Stage = db.Inquiries.Where(i => (i.Members.Any(m => m.StudentId == s.UserId) || (i.StudentId == s.UserId && !i.Members.Any())) && i.Status != InquiryStatus.Draft)
            .OrderByDescending(i => i.Status == InquiryStatus.Matched ? 3 : i.Status == InquiryStatus.Offered ? 2 : i.Status == InquiryStatus.Sent ? 1 : 0)
            .ThenByDescending(i => i.CreatedAt).ThenBy(i => i.Id)
            .Select(i => (InquiryStatus?)i.Status).FirstOrDefault()
    });

    private IQueryable<D.SupervisorRow> SupervisorRows(DateTime cutoff) => db.Supervisors.AsNoTracking().Select(s => new D.SupervisorRow
    {
        UserId = s.UserId,
        DisplayName = s.DisplayName,
        ContactEmail = s.ContactEmail,
        AcceptingInquiries = s.AcceptingInquiries,
        ProjectCount = s.Projects.Count(p => p.Status != ProjectStatus.Archived),
        InquiryCount = s.Inquiries.Count,
        StaleCount = s.Inquiries.Count(i => (i.Status == InquiryStatus.Sent || i.Status == InquiryStatus.Offered) && i.CreatedAt < cutoff),
        MatchRate = s.Inquiries.Count == 0 ? null : (double)s.Inquiries.Count(i => i.Status == InquiryStatus.Matched) / s.Inquiries.Count
    });

    private static IOrderedQueryable<T> Order<T, TKey>(IQueryable<T> query, System.Linq.Expressions.Expression<Func<T, TKey>> key, bool descending) =>
        descending ? query.OrderByDescending(key) : query.OrderBy(key);

    private IQueryable<Guid> TakenProjectIds() => db.Database.IsNpgsql()
        ? db.Database.SqlQuery<Guid>($"select p as \"Value\" from public.taken_project_ids() as p")
        : db.Inquiries.Where(i => i.ProjectId != null && i.Members.Any(m => m.Response == InquiryResponse.Accepted))
            .Select(i => i.ProjectId!.Value).Distinct();

    public async Task<D.CataloguePage> Catalogue(CatalogueQuery q, CancellationToken ct, Guid? studentId = null)
    {
        var projects = db.Projects.AsNoTracking();
        var topics = await db.Topics.AsNoTracking().Where(t => t.Projects.Any()).OrderBy(t => t.Name).ToListAsync(ct);
        if (q.SupervisorId is { } supervisor)
        {
            projects = projects.Where(p => p.SupervisorId == supervisor);
        }

        if (q.Status is { } status)
        {
            projects = projects.Where(p => p.Status == status);
        }

        if (q.TopicIds.Count > 0)
        {
            projects = projects.Where(p => p.Topics.Any(t => q.TopicIds.Contains(t.Id)));
        }

        if (q.Search?.Trim().ToLowerInvariant() is { Length: > 0 } search)
        {
            projects = projects.Where(p => p.Title.ToLower().Contains(search) || p.Description.ToLower().Contains(search)
                || p.Supervisor.DisplayName.ToLower().Contains(search) || p.Topics.Any(t => t.Name.ToLower().Contains(search)));
        }

        var takenProjects = TakenProjectIds();
        if (q.Taken is { } taken)
        {
            projects = projects.Where(p => takenProjects.Contains(p.Id) == taken);
        }
        var savedProjects = db.Students.Where(student => student.UserId == studentId).SelectMany(student => student.SavedProjects);
        var total = await projects.CountAsync(ct);
        var pinned = projects.OrderByDescending(p => savedProjects.Any(saved => saved.Id == p.Id));
        var ordered = q.Sort switch
        {
            "Supervisor" => q.Descending ? pinned.ThenByDescending(p => p.Supervisor.DisplayName.ToLower()) : pinned.ThenBy(p => p.Supervisor.DisplayName.ToLower()),
            "Status" => q.Descending ? pinned.ThenByDescending(p => p.Status) : pinned.ThenBy(p => p.Status),
            "Project" => q.Descending ? pinned.ThenByDescending(p => p.Title.ToLower()) : pinned.ThenBy(p => p.Title.ToLower()),
            _ => throw ServiceException.Validation(nameof(Catalogue), "Choose a valid catalogue sort.")
        };
        var rows = await ordered.ThenBy(p => p.Id).Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .Include(p => p.Supervisor).Include(p => p.Topics).AsSplitQuery().ToListAsync(ct);
        var ids = rows.Select(p => p.Id).ToList();
        var pageTaken = (await takenProjects.Where(id => ids.Contains(id)).ToListAsync(ct)).ToHashSet();
        var pageSaved = (await savedProjects.Where(p => ids.Contains(p.Id)).Select(p => p.Id).ToListAsync(ct)).ToHashSet();
        return new(rows.Select(p =>
        {
            var dto = p.ToDtoWithTopics();
            dto.Taken = pageTaken.Contains(p.Id);
            return new D.CatalogueRow(dto, p.Supervisor.DisplayName, pageSaved.Contains(p.Id));
        }).ToList(), total, topics.Select(t => t.ToDto()).ToList());
    }

    public async Task<D.ReadPage<D.StudentRow>> Students(ReadQuery q, CancellationToken ct)
    {
        var rows = StudentRows();
        var counts = new Dictionary<string, int>
        {
            ["all"] = await rows.CountAsync(ct),
            ["not-started"] = await rows.CountAsync(s => s.Stage == null, ct),
            ["sent"] = await rows.CountAsync(s => s.Stage == InquiryStatus.Sent || s.Stage == InquiryStatus.Offered, ct),
            ["matched"] = await rows.CountAsync(s => s.Stage == InquiryStatus.Matched, ct),
            ["closed"] = await rows.CountAsync(s => s.Stage == InquiryStatus.Closed, ct)
        };
        rows = q.Filter switch
        {
            "all" => rows,
            "not-started" => rows.Where(s => s.Stage == null),
            "sent" => rows.Where(s => s.Stage == InquiryStatus.Sent || s.Stage == InquiryStatus.Offered),
            "matched" => rows.Where(s => s.Stage == InquiryStatus.Matched),
            "closed" => rows.Where(s => s.Stage == InquiryStatus.Closed),
            _ => throw ServiceException.Validation(nameof(Students), "Choose a valid student filter.")
        };
        if (q.Search?.Trim().ToLowerInvariant() is { Length: > 0 } search)
        {
            rows = rows.Where(s => s.DisplayName.ToLower().Contains(search));
        }

        var total = await rows.CountAsync(ct);
        var ordered = q.Sort switch
        {
            "Name" => Order(rows, s => s.DisplayName.ToLower(), q.Descending),
            "Progress" => Order(rows, s => s.Stage, q.Descending),
            "Inquiries" => Order(rows, s => s.InquiryCount, q.Descending),
            "Last activity" => Order(rows, s => s.LastActivity, q.Descending),
            _ => throw ServiceException.Validation(nameof(Students), "Choose a valid student sort.")
        };
        return new(await ordered.ThenBy(s => s.UserId).Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToListAsync(ct), total, counts);
    }

    public async Task<D.ReadPage<D.SupervisorRow>> Supervisors(ReadQuery q, CancellationToken ct)
    {
        var rows = SupervisorRows(DateTime.UtcNow.AddDays(-7));
        var counts = new Dictionary<string, int>
        {
            ["all"] = await rows.CountAsync(ct), ["accepting"] = await rows.CountAsync(s => s.AcceptingInquiries, ct),
            ["paused"] = await rows.CountAsync(s => !s.AcceptingInquiries, ct), ["stale"] = await rows.CountAsync(s => s.StaleCount > 0, ct)
        };
        rows = q.Filter switch
        {
            "all" => rows, "accepting" => rows.Where(s => s.AcceptingInquiries),
            "paused" => rows.Where(s => !s.AcceptingInquiries), "stale" => rows.Where(s => s.StaleCount > 0),
            _ => throw ServiceException.Validation(nameof(Supervisors), "Choose a valid supervisor filter.")
        };
        if (q.Search?.Trim().ToLowerInvariant() is { Length: > 0 } search)
        {
            rows = rows.Where(s => s.DisplayName.ToLower().Contains(search) || s.ContactEmail.ToLower().Contains(search));
        }

        var total = await rows.CountAsync(ct);
        var ordered = q.Sort switch
        {
            "Name" => Order(rows, s => s.DisplayName.ToLower(), q.Descending),
            "Projects" => Order(rows, s => s.ProjectCount, q.Descending),
            "Inquiries" => Order(rows, s => s.InquiryCount, q.Descending),
            "Open 7+ days" => Order(rows, s => s.StaleCount, q.Descending),
            "Match rate" => Order(rows, s => s.MatchRate, q.Descending),
            "Accepting" => Order(rows, s => s.AcceptingInquiries, q.Descending),
            _ => throw ServiceException.Validation(nameof(Supervisors), "Choose a valid supervisor sort.")
        };
        return new(await ordered.ThenBy(s => s.UserId).Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToListAsync(ct), total, counts);
    }

    private IQueryable<Inquiry> Inquiries(ReadQuery q)
    {
        var rows = db.Inquiries.AsNoTracking();
        if (q.StudentId is { } student)
        {
            rows = rows.Where(i => i.Members.Any(m => m.StudentId == student) || (i.StudentId == student && !i.Members.Any()));
        }

        if (q.SupervisorId is { } supervisor)
        {
            rows = rows.Where(i => i.SupervisorId == supervisor);
        }

        if (q.ProjectId is { } project)
        {
            rows = rows.Where(i => i.ProjectId == project);
        }

        return rows;
    }

    public async Task<D.ReadPage<D.AdminInquiryRow>> InquiryPage(ReadQuery q, CancellationToken ct)
    {
        var rows = Inquiries(q);
        var total = await rows.CountAsync(ct);
        var ordered = q.Sort switch
        {
            "Student" => Order(rows, i => i.Student.DisplayName.ToLower(), q.Descending),
            "Supervisor" => Order(rows, i => i.Supervisor.DisplayName.ToLower(), q.Descending),
            "Project" => Order(rows, i => i.Project == null ? "" : i.Project.Title.ToLower(), q.Descending),
            "Status" => Order(rows, i => i.Status, q.Descending),
            "Sent" or "Name" => Order(rows, i => i.CreatedAt, q.Descending),
            _ => throw ServiceException.Validation(nameof(InquiryPage), "Choose a valid inquiry sort.")
        };
        var items = await ordered.ThenBy(i => i.Id).Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .Include(i => i.Student).Include(i => i.Supervisor).Include(i => i.Project).Include(i => i.Members).ToListAsync(ct);
        return new(items.Select(i => new D.AdminInquiryRow(i.ToDto(), i.Student.DisplayName, i.Supervisor.DisplayName,
            i.Supervisor.ContactEmail, i.Project?.Title)).ToList(), total, []);
    }

    public async Task<D.ReadPage<D.AdminProjectRow>> ProjectPage(ReadQuery q, bool saved, CancellationToken ct)
    {
        if (saved && q.StudentId is null)
        {
            throw ServiceException.Validation(nameof(ProjectPage), "Choose a student for saved projects.");
        }

        var projects = db.Projects.AsNoTracking();
        if (q.SupervisorId is { } supervisor)
        {
            projects = projects.Where(p => p.SupervisorId == supervisor);
        }

        if (saved && q.StudentId is { } student)
        {
            projects = projects.Where(p => db.Students.Where(s => s.UserId == student).SelectMany(s => s.SavedProjects).Any(savedProject => savedProject.Id == p.Id));
        }

        var total = await projects.CountAsync(ct);
        var saves = db.Set<Dictionary<string, object>>("student_saved_projects");
        var rows = projects.Select(p => new
        {
            Project = p, Supervisor = p.Supervisor.DisplayName, Inquiries = p.Inquiries.Count,
            Saves = saves.Count(s => EF.Property<Guid>(s, "project_id") == p.Id),
            Inquired = p.Inquiries.Any(i => i.Members.Any(m => m.StudentId == q.StudentId) || (i.StudentId == q.StudentId && !i.Members.Any()))
        });
        var ordered = q.Sort switch
        {
            "Inquiries" => Order(rows, p => p.Inquiries, q.Descending), "Saves" => Order(rows, p => p.Saves, q.Descending),
            "Status" => Order(rows, p => p.Project.Status, q.Descending), "Inquired" => Order(rows, p => p.Inquired, q.Descending),
            "Project" or "Name" => Order(rows, p => p.Project.Title.ToLower(), q.Descending),
            _ => throw ServiceException.Validation(nameof(ProjectPage), "Choose a valid project sort.")
        };
        var items = await ordered.ThenBy(p => p.Project.Id).Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .Select(p => new D.AdminProjectRow(new D.Project { Id = p.Project.Id, Title = p.Project.Title, SupervisorId = p.Project.SupervisorId,
                Status = p.Project.Status, CreatedAt = p.Project.CreatedAt, UpdatedAt = p.Project.UpdatedAt },
                p.Supervisor, p.Inquiries, p.Saves, p.Inquired)).ToListAsync(ct);
        return new(items, total, []);
    }

    public async Task<D.AdminRecord> Record(string kind, Guid id, CancellationToken ct)
    {
        var topics = (await db.Topics.AsNoTracking().OrderBy(t => t.Name).ToListAsync(ct)).Select(t => t.ToDto()).ToList();
        if (kind == "students")
        {
            var profile = await db.Students.AsNoTracking().Include(s => s.TopicInterests).SingleOrDefaultAsync(s => s.UserId == id, ct)
                ?? throw ServiceException.NotFound(nameof(Record), "Student not found.");
            var stats = await StudentRows().SingleAsync(s => s.UserId == id, ct);
            var dto = profile.ToDto(); dto.TopicInterests = profile.TopicInterests.Select(t => t.ToDto()).ToList();
            return new(dto, null, null, topics, stats.InquiryCount, await db.Students.Where(s => s.UserId == id).SelectMany(s => s.SavedProjects).CountAsync(ct), null, stats.Stage);
        }
        if (kind == "supervisors")
        {
            var profile = await db.Supervisors.AsNoTracking().Include(s => s.TopicInterests).SingleOrDefaultAsync(s => s.UserId == id, ct)
                ?? throw ServiceException.NotFound(nameof(Record), "Supervisor not found.");
            var stats = await SupervisorRows(DateTime.UtcNow.AddDays(-7)).SingleAsync(s => s.UserId == id, ct);
            var dto = profile.ToDto(); dto.TopicInterests = profile.TopicInterests.Select(t => t.ToDto()).ToList();
            return new(null, dto, null, topics, stats.InquiryCount, 0, stats.MatchRate, null);
        }
        if (kind == "projects")
        {
            var project = await db.Projects.AsNoTracking().Include(p => p.Topics).Include(p => p.Supervisor).SingleOrDefaultAsync(p => p.Id == id, ct)
                ?? throw ServiceException.NotFound(nameof(Record), "Project not found.");
            var dto = project.ToDtoWithTopics();
            dto.Taken = await TakenProjectIds().ContainsAsync(project.Id, ct);
            return new(null, project.Supervisor.ToDto(), dto, topics,
                await db.Inquiries.CountAsync(i => i.ProjectId == id, ct),
                await db.Set<Dictionary<string, object>>("student_saved_projects").CountAsync(s => EF.Property<Guid>(s, "project_id") == id, ct), null, null);
        }
        throw ServiceException.Validation(nameof(Record), "Choose a valid record type.");
    }

    private async Task<List<D.StatusCount>> Statuses(IQueryable<Inquiry> rows, CancellationToken ct) =>
        await rows.GroupBy(i => i.Status).Select(g => new D.StatusCount(g.Key, g.Count())).ToListAsync(ct);

    public async Task<D.DashboardSummary> Summary(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var students = StudentRows();
        var statuses = await Statuses(db.Inquiries, ct);
        int Count(InquiryStatus status) => statuses.SingleOrDefault(s => s.Status == status)?.Count ?? 0;
        return new(now, await students.CountAsync(ct), await students.CountAsync(s => s.Stage == InquiryStatus.Matched, ct),
            await students.CountAsync(s => s.Stage == null, ct), await students.CountAsync(s => s.Stage == InquiryStatus.Sent || s.Stage == InquiryStatus.Offered, ct),
            await students.CountAsync(s => s.Stage == InquiryStatus.Closed, ct),
            await db.Inquiries.CountAsync(i => (i.Status == InquiryStatus.Sent || i.Status == InquiryStatus.Offered) && i.CreatedAt < now.AddDays(-7), ct),
            statuses.Sum(s => s.Count), Count(InquiryStatus.Matched), Count(InquiryStatus.Sent) + Count(InquiryStatus.Offered),
            await db.Projects.CountAsync(p => p.Status == ProjectStatus.Available, ct));
    }

    public async Task<D.InquiryInsight> InquiryInsights(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var statuses = await Statuses(db.Inquiries, ct);
        int Count(InquiryStatus status) => statuses.SingleOrDefault(s => s.Status == status)?.Count ?? 0;
        var weeks = new List<D.WeekCounts>();
        for (var week = 7; week >= 0; week--)
        {
            var start = now.AddDays(-7 * (week + 1)); var end = now.AddDays(-7 * week);
            weeks.Add(new(week, await Statuses(db.Inquiries.Where(i => i.CreatedAt > start && i.CreatedAt <= end), ct)));
        }
        return new(statuses.Sum(s => s.Count), Count(InquiryStatus.Matched), Count(InquiryStatus.Closed), Count(InquiryStatus.Sent) + Count(InquiryStatus.Offered), weeks);
    }

    public async Task<D.ProjectInsight> ProjectInsights(CancellationToken ct)
    {
        var active = db.Projects.Where(p => p.Status != ProjectStatus.Archived);
        var saves = db.Set<Dictionary<string, object>>("student_saved_projects");
        var top = await active.OrderByDescending(p => p.Inquiries.Count)
            .ThenByDescending(p => saves.Count(s => EF.Property<Guid>(s, "project_id") == p.Id)).ThenBy(p => p.Id).Take(10)
            .Select(p => new D.RankedProject(p.Id, p.Title, p.Inquiries.Count, saves.Count(s => EF.Property<Guid>(s, "project_id") == p.Id))).ToListAsync(ct);
        return new(top, await active.GroupBy(p => p.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Status, g => g.Count, ct));
    }

    public async Task<D.SupervisorInsight> SupervisorInsights(CancellationToken ct)
    {
        var top = await db.Supervisors.AsNoTracking().OrderByDescending(s => s.Inquiries.Count).ThenBy(s => s.UserId)
            .Take(10).Select(s => new { s.UserId, s.DisplayName }).ToListAsync(ct);
        var ids = top.Select(s => s.UserId).ToList();
        var counts = await db.Inquiries.Where(i => ids.Contains(i.SupervisorId)).GroupBy(i => new { i.SupervisorId, i.Status })
            .Select(g => new { g.Key.SupervisorId, g.Key.Status, Count = g.Count() }).ToListAsync(ct);
        var rows = SupervisorRows(DateTime.UtcNow.AddDays(-7)).Where(s => s.AcceptingInquiries);
        var buckets = new List<int>();
        for (var b = 0; b < 5; b++)
        {
            var min = b / 5d; var max = (b + 1) / 5d;
            buckets.Add(await rows.CountAsync(s => s.MatchRate >= min && (s.MatchRate < max || (max == 1 && s.MatchRate == 1)), ct));
        }
        buckets.Add(await rows.CountAsync(s => s.MatchRate == null, ct));
        return new(top.Select(s => new D.RankedSupervisor(s.DisplayName, counts.Where(c => c.SupervisorId == s.UserId).Select(c => new D.StatusCount(c.Status, c.Count)).ToList())).ToList(), buckets, await rows.CountAsync(ct));
    }

    public async Task<D.TopicInsight> TopicInsights(CancellationToken ct)
    {
        var names = await db.Topics.AsNoTracking().OrderBy(t => t.Name).Select(t => new { t.Id, t.Name }).ToListAsync(ct);
        var counts = await db.Topics.SelectMany(t => t.Projects.Where(p => p.Status != ProjectStatus.Archived)
            .SelectMany(p => p.Inquiries.Select(i => new { TopicId = t.Id, i.Status })))
            .GroupBy(x => new { x.TopicId, x.Status }).Select(g => new { g.Key.TopicId, g.Key.Status, Count = g.Count() }).ToListAsync(ct);
        return new(names.Select(t => new D.TopicCounts(t.Name, counts.Where(c => c.TopicId == t.Id).Select(c => new D.StatusCount(c.Status, c.Count)).ToList())).ToList());
    }
}
