using ReleaseGateApi.Domain.Entities;

namespace ReleaseGateApi.Domain.Abstractions;

public interface IReleaseRepository
{
    Task AddAsync(Release release, CancellationToken cancellationToken);

    Task<Release?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Release>> ListAsync(string? serviceName, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
