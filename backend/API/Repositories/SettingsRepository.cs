using API.Exceptions;
using API.Models;
using API.Models.Data;
using API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace API.Repositories;

public class SettingsRepository(ApplicationDbContext db) : ISettingsRepository
{
    private readonly ApplicationDbContext _db = db;

    public async Task<AppSettings> GetSettings(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _db.AppSettings.AsNoTracking().SingleOrDefaultAsync(cancellationToken) ?? new AppSettings();
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(GetSettings), exception);
        }
    }

    public async Task<AppSettings> UpdateSettings(int maxGroupSize, CancellationToken cancellationToken = default)
    {
        try
        {
            var settings = await _db.AppSettings.SingleOrDefaultAsync(cancellationToken);
            if (settings is null)
            {
                settings = new AppSettings { MaxGroupSize = maxGroupSize };
                _db.AppSettings.Add(settings);
                await _db.SaveChangesAsync(cancellationToken);
            }
            else
            {
                settings.MaxGroupSize = maxGroupSize;
                await _db.SaveChangesOrForbiddenAsync(nameof(UpdateSettings), cancellationToken);
            }
            return settings;
        }
        catch (Exception exception) when (exception is not RepositoryException)
        {
            throw new RepositoryException(nameof(UpdateSettings), exception);
        }
    }
}
