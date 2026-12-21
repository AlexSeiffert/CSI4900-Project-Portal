using API.Exceptions;
using API.Models;
using API.Models.Data;
using API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace API.Repositories;

public class SupervisorRepository(ApplicationDbContext db) : ISupervisorRepository
{
    private readonly ApplicationDbContext _db = db;

    public async Task<List<Supervisor>> GetSupervisors(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _db.Supervisors.AsNoTracking()
                .OrderBy(profile => profile.DisplayName).ToListAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(GetSupervisors), exception);
        }
    }

    public async Task<Supervisor?> GetSupervisorForInquiry(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _db.Supervisors.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId, cancellationToken);
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(GetSupervisorForInquiry), exception);
        }
    }

    public async Task<Supervisor?> GetSupervisorById(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await SupervisorWithRelations()
                .SingleOrDefaultAsync(profile => profile.UserId == userId, cancellationToken);
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(GetSupervisorById), exception);
        }
    }

    public async Task<Supervisor> UpdateSupervisor(Supervisor profile, IReadOnlyCollection<Guid> topicIds, CancellationToken cancellationToken = default)
    {
        try
        {
            await _db.ReplaceTopics(profile.TopicInterests, topicIds, nameof(UpdateSupervisor), cancellationToken);
            // Returns Forbidden if the database blocks this user from editing this profile.
            await _db.SaveChangesOrForbiddenAsync(nameof(UpdateSupervisor), cancellationToken);
            return profile;
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(UpdateSupervisor), exception);
        }
    }

    private IQueryable<Supervisor> SupervisorWithRelations()
    {
        return _db.Supervisors.Include(supervisor => supervisor.TopicInterests)
            .Include(supervisor => supervisor.Projects)
            .Include(supervisor => supervisor.Inquiries).ThenInclude(inquiry => inquiry.Members)
            .AsSplitQuery();
    }
}
