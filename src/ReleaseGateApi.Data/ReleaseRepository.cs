using Microsoft.EntityFrameworkCore;
using ReleaseGateApi.Domain.Abstractions;
using ReleaseGateApi.Domain.Entities;

namespace ReleaseGateApi.Data;

public sealed class ReleaseRepository : IReleaseRepository
{
    private readonly ReleaseGateDbContext _dbContext;

    public ReleaseRepository(ReleaseGateDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(Release release, CancellationToken cancellationToken)
    {
        await _dbContext.Releases.AddAsync(release, cancellationToken);
    }

    public Task<Release?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.Releases
            .Include(release => release.Checks)
            .FirstOrDefaultAsync(release => release.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Release>> ListAsync(string? serviceName, CancellationToken cancellationToken)
    {
        var query = _dbContext.Releases.AsNoTracking().AsQueryable();

        // EF Core parameterizes this comparison; the filter is never concatenated into SQL.
        if (!string.IsNullOrWhiteSpace(serviceName))
        {
            query = query.Where(release => release.ServiceName == serviceName);
        }

        return await query
            .OrderByDescending(release => release.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
