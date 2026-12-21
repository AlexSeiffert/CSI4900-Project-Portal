using API.Exceptions;
using API.Models;
using API.Models.Data;
using API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace API.Repositories;

public class InquiryRepository(ApplicationDbContext db) : IInquiryRepository
{
    private readonly ApplicationDbContext _db = db;

    public async Task<List<Inquiry>> GetInquiries(CancellationToken cancellationToken = default)
    {
        try
        {
            return await InquiryQuery().ToListAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(GetInquiries), exception);
        }
    }

    // The inquiries the student is a member of (a creator who declined has left).
    public async Task<List<Inquiry>> GetInquiriesByStudentId(Guid studentId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await InquiryQuery().Where(inquiry => inquiry.Members.Any(member => member.StudentId == studentId))
                .ToListAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(GetInquiriesByStudentId), exception);
        }
    }

    public async Task<List<Inquiry>> GetInquiriesBySupervisorId(Guid supervisorId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await InquiryQuery().Where(inquiry => inquiry.SupervisorId == supervisorId)
                .Include(inquiry => inquiry.Members).ThenInclude(member => member.Student)
                .ToListAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(GetInquiriesBySupervisorId), exception);
        }
    }

    public async Task<List<Inquiry>> GetInquiriesByProjectId(Guid projectId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await InquiryQuery().Where(inquiry => inquiry.ProjectId == projectId).ToListAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(GetInquiriesByProjectId), exception);
        }
    }

    public async Task<Inquiry?> GetInquiryById(Guid inquiryId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await InquiryWithRelations().SingleOrDefaultAsync(inquiry => inquiry.Id == inquiryId, cancellationToken);
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(GetInquiryById), exception);
        }
    }

    public async Task<Inquiry> CreateInquiry(Inquiry inquiry, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var transaction = _db.Database.IsRelational() ? await _db.Database.BeginTransactionAsync(cancellationToken) : null;
            if (_db.Database.IsNpgsql())
            {
                await _db.Database.ExecuteSqlAsync($"select pg_advisory_xact_lock(hashtextextended({$"inquiry:{inquiry.StudentId}:{inquiry.RequestKey}"}, 0))", cancellationToken);
            }

            if (inquiry.RequestKey is { } key && await FindByRequestKey(inquiry.StudentId, key, cancellationToken) is { } existing)
            {
                return existing;
            }

            _db.Inquiries.Add(inquiry);
            await _db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return await InquiryWithRelations().SingleAsync(saved => saved.Id == inquiry.Id, cancellationToken);
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(CreateInquiry), exception);
        }
    }

    public Task<Inquiry?> FindByRequestKey(Guid studentId, Guid requestKey, CancellationToken cancellationToken = default) =>
        InquiryWithRelations().SingleOrDefaultAsync(i => i.StudentId == studentId && i.RequestKey == requestKey, cancellationToken);

    public async Task<bool> IsCommitted(Guid studentId, CancellationToken cancellationToken = default)
    {
        if (_db.Database.IsNpgsql())
        {
            return await _db.Database.SqlQuery<bool>($"select public.student_is_committed({studentId}) as \"Value\"").SingleAsync(cancellationToken);
        }

        return await _db.StudentCommitments.AnyAsync(c => c.StudentId == studentId, cancellationToken);
    }

    public async Task<Guid[]> GetCommittedStudentIds(IReadOnlyCollection<Guid> studentIds, CancellationToken cancellationToken = default)
    {
        if (studentIds.Count == 0) return [];
        var ids = studentIds.ToArray();
        if (_db.Database.IsNpgsql())
            return [.. await _db.Database.SqlQuery<Guid>($"select s as \"Value\" from unnest({ids}) as s where public.student_is_committed(s)").ToListAsync(cancellationToken)];
        return await _db.StudentCommitments.Where(c => ids.Contains(c.StudentId)).Select(c => c.StudentId).Distinct().ToArrayAsync(cancellationToken);
    }

    public async Task<Inquiry> MarkSent(Guid inquiryId, Guid studentId, CancellationToken cancellationToken = default)
    {
        if (_db.Database.IsNpgsql())
        {
            await ExecuteWorkflow($"select public.confirm_inquiry_sent({inquiryId})", nameof(MarkSent), cancellationToken);
            _db.ChangeTracker.Clear();
        }
        else
        {
            var inquiry = await _db.Inquiries.SingleAsync(i => i.Id == inquiryId, cancellationToken);
            if (inquiry.Status == InquiryStatus.Draft)
            {
                inquiry.Status = InquiryStatus.Sent;
                inquiry.SentAt = DateTime.UtcNow;
                inquiry.SentByStudentId = studentId;
                await _db.SaveChangesAsync(cancellationToken);
            }
        }
        return (await GetInquiryById(inquiryId, cancellationToken))!;
    }

    public async Task<Inquiry> Offer(Guid inquiryId, CancellationToken cancellationToken = default)
    {
        if (_db.Database.IsNpgsql())
        {
            await ExecuteWorkflow($"select public.offer_inquiry({inquiryId})", nameof(Offer), cancellationToken);
            _db.ChangeTracker.Clear();
        }
        else
        {
            var inquiry = await _db.Inquiries.Include(i => i.Members).SingleAsync(i => i.Id == inquiryId, cancellationToken);
            foreach (var member in inquiry.Members)
            {
                if (await IsCommitted(member.StudentId, cancellationToken))
                {
                    member.Response = InquiryResponse.Ineligible;
                }
            }

            if (!inquiry.Members.Any(m => m.Response == InquiryResponse.Pending))
            {
                throw new RepositoryException(nameof(Offer), new InvalidOperationException("No eligible students remain."), ErrorType.Conflict);
            }

            inquiry.Status = InquiryStatus.Offered;
            await _db.SaveChangesAsync(cancellationToken);
        }
        return (await GetInquiryById(inquiryId, cancellationToken))!;
    }

    // Null when no student has that email. Postgres never lets the caller read other users' rows,
    // so it asks find_student_by_email() (migration 0009) instead.
    public async Task<Guid?> FindStudentIdByEmail(string email, CancellationToken cancellationToken = default)
    {
        try
        {
            var normalized = email.Trim().ToLowerInvariant();
            if (!_db.Database.IsRelational())
            {
                return await _db.Users.Where(user => user.Email.ToLower() == normalized
                        && _db.Students.Any(student => student.UserId == user.Id))
                    .Select(user => (Guid?)user.Id).FirstOrDefaultAsync(cancellationToken);
            }
            try
            {
                return await _db.Database.SqlQuery<Guid>($"select public.find_student_by_email({normalized}) as \"Value\"")
                    .SingleAsync(cancellationToken);
            }
            catch (Exception exception) when (IsNotFound(exception))
            {
                return null;
            }
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(FindStudentIdByEmail), exception);
        }
    }

    public async Task<Dictionary<Guid, string>> GetMemberEmails(Guid inquiryId, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!_db.Database.IsRelational())
            {
                return await _db.InquiryMembers.Where(member => member.InquiryId == inquiryId)
                    .Join(_db.Users, member => member.StudentId, user => user.Id, (member, user) => new { member.StudentId, user.Email })
                    .ToDictionaryAsync(row => row.StudentId, row => row.Email, cancellationToken);
            }
            var rows = await _db.Database.SqlQuery<MemberEmailRow>(
                    $"select student_id as \"StudentId\", email as \"Email\" from public.inquiry_member_emails({inquiryId})")
                .ToListAsync(cancellationToken);
            return rows.ToDictionary(row => row.StudentId, row => row.Email);
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(GetMemberEmails), exception);
        }
    }

    public async Task UpdateDraft(Inquiry inquiry, string? message, IReadOnlyList<Guid> memberIds, CancellationToken cancellationToken = default)
    {
        await using var transaction = _db.Database.IsRelational() ? await _db.Database.BeginTransactionAsync(cancellationToken) : null;
        if (_db.Database.IsNpgsql())
        {
            await _db.Database.ExecuteSqlAsync($"select 1 from public.inquiries where id = {inquiry.Id} for update", cancellationToken);
            await _db.Entry(inquiry).ReloadAsync(cancellationToken);
            foreach (var member in inquiry.Members.ToList())
            {
                _db.Entry(member).State = EntityState.Detached;
            }

            inquiry.Members.Clear();
            await _db.Entry(inquiry).Collection(i => i.Members).Query().LoadAsync(cancellationToken);
            if (inquiry.Status != InquiryStatus.Draft)
            {
                throw API.Exceptions.ServiceException.Validation(nameof(UpdateDraft), "This request has already been sent.");
            }
        }
        var removed = inquiry.Members.Where(m => !memberIds.Contains(m.StudentId)).ToList();
        _db.InquiryMembers.RemoveRange(removed);
        await _db.SaveChangesAsync(cancellationToken);
        inquiry.Message = message;
        foreach (var id in memberIds.Where(id => inquiry.Members.All(m => m.StudentId != id)))
        {
            inquiry.Members.Add(new InquiryMember { InquiryId = inquiry.Id, StudentId = id });
        }

        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
    }

    public async Task AddMember(InquiryMember member, CancellationToken cancellationToken = default)
    {
        try
        {
            _db.InquiryMembers.Add(member);
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(AddMember), exception);
        }
    }

    public async Task<bool> RemoveMember(Guid inquiryId, Guid studentId, CancellationToken cancellationToken = default)
    {
        try
        {
            var member = await _db.InquiryMembers
                .SingleOrDefaultAsync(row => row.InquiryId == inquiryId && row.StudentId == studentId, cancellationToken);
            if (member == null)
            {
                return false;
            }
            await DeleteMember(member, cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(RemoveMember), exception);
        }
    }

    public async Task SaveInquiry(Inquiry inquiry, CancellationToken cancellationToken = default)
    {
        try
        {
            await _db.SaveChangesOrForbiddenAsync(nameof(SaveInquiry), cancellationToken);
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(SaveInquiry), exception);
        }
    }

    public async Task<RespondOutcome> Respond(Guid inquiryId, Guid studentId, bool accept, CancellationToken cancellationToken = default)
    {
        try
        {
            _db.ChangeTracker.Clear();
            var others = await _db.InquiryMembers.Where(m => m.StudentId == studentId && m.InquiryId != inquiryId
                && m.Response == InquiryResponse.Pending && m.Inquiry.Status == InquiryStatus.Offered)
                .Select(m => m.InquiryId).ToListAsync(cancellationToken);
            InquiryStatus status;
            if (_db.Database.IsNpgsql())
            {
                var result = await _db.Database.SqlQuery<string>(
                    $"select public.respond_to_inquiry_with_status({inquiryId}, {accept})::text as \"Value\"")
                    .SingleAsync(cancellationToken);
                status = Enum.Parse<InquiryStatus>(result, ignoreCase: true);
                _db.ChangeTracker.Clear();
            }
            else
            {
                if (accept && await IsCommitted(studentId, cancellationToken))
                {
                    throw new RepositoryException(nameof(Respond), new InvalidOperationException("You have already accepted a project."), ErrorType.Conflict);
                }

                status = await Answer(inquiryId, studentId, accept, cancellationToken);
                if (accept)
                {
                    _db.StudentCommitments.Add(new StudentCommitment { StudentId = studentId, InquiryId = inquiryId, AcceptedAt = DateTime.UtcNow });
                    foreach (var other in others)
                    {
                        var inquiry = await _db.Inquiries.Include(i => i.Members).SingleAsync(i => i.Id == other, cancellationToken);
                        inquiry.Members.Single(m => m.StudentId == studentId).Response = InquiryResponse.Ineligible;
                        if (InquiryRules.Outcome(inquiry.Members) is { } outcome)
                        {
                            inquiry.Status = outcome;
                        }
                    }
                    await _db.SaveChangesAsync(cancellationToken);
                }
            }
            return new RespondOutcome(status, accept ? others : []);
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(Respond), exception);
        }
    }

    public async Task<InquiryAttachment> AddAttachment(InquiryAttachment attachment, CancellationToken cancellationToken = default)
    {
        try
        {
            _db.InquiryAttachments.Add(attachment);
            await _db.SaveChangesAsync(cancellationToken);
            return attachment;
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(AddAttachment), exception);
        }
    }

    private async Task<InquiryStatus> Answer(Guid inquiryId, Guid studentId, bool accept, CancellationToken cancellationToken)
    {
        var inquiry = await _db.Inquiries.Include(row => row.Members).SingleAsync(row => row.Id == inquiryId, cancellationToken);
        var member = inquiry.Members.SingleOrDefault(row => row.StudentId == studentId);
        if (inquiry.Status != InquiryStatus.Offered || member is not { Response: InquiryResponse.Pending })
        {
            throw new RepositoryException(nameof(Respond),
                new InvalidOperationException("The offer is no longer open for this student."), ErrorType.Conflict);
        }

        member.Response = accept ? InquiryResponse.Accepted : InquiryResponse.Declined;
        await _db.SaveChangesOrForbiddenAsync(nameof(Respond), cancellationToken);
        if (InquiryRules.Outcome(inquiry.Members) is { } outcome)
        {
            inquiry.Status = outcome;
            await _db.SaveChangesOrForbiddenAsync(nameof(Respond), cancellationToken);
        }
        if (!accept)
        {
            await DeleteMember(member, cancellationToken);
        }
        return inquiry.Status;
    }

    private async Task DeleteMember(InquiryMember member, CancellationToken cancellationToken)
    {
        if (!_db.Database.IsRelational())
        {
            // Postgres does this itself (remove_member_attachments() in migration 0010).
            var attachments = await _db.InquiryAttachments
                .Where(row => row.InquiryId == member.InquiryId && row.StudentId == member.StudentId).ToListAsync(cancellationToken);
            _db.InquiryAttachments.RemoveRange(attachments);
        }
        _db.InquiryMembers.Remove(member);
        await _db.SaveChangesOrForbiddenAsync(nameof(RemoveMember), cancellationToken);
    }

    private async Task ExecuteWorkflow(FormattableString sql, string operation, CancellationToken cancellationToken)
    {
        try { await _db.Database.ExecuteSqlAsync(sql, cancellationToken); }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(operation, exception);
        }
    }

    private static bool IsNotFound(Exception exception)
    {
        return exception is PostgresException { SqlState: PostgresErrorCodes.NoDataFound }
            || exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.NoDataFound };
    }

    private IQueryable<Inquiry> InquiryQuery()
    {
        return _db.Inquiries.AsNoTracking().Include(inquiry => inquiry.Members).ThenInclude(member => member.Student).OrderByDescending(inquiry => inquiry.CreatedAt).ThenBy(inquiry => inquiry.Id);
    }

    private IQueryable<Inquiry> InquiryWithRelations()
    {
        return _db.Inquiries
            .Include(inquiry => inquiry.Student)
            .Include(inquiry => inquiry.Supervisor)
            .Include(inquiry => inquiry.Project)
            .Include(inquiry => inquiry.Members).ThenInclude(member => member.Student)
            .Include(inquiry => inquiry.Attachments)
            .AsSingleQuery();
    }

    private sealed class MemberEmailRow
    {
        public Guid StudentId { get; set; }
        public string Email { get; set; } = string.Empty;
    }
}
