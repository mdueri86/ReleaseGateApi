using ReleaseGateApi.Domain.Abstractions;
using ReleaseGateApi.Domain.Entities;
using ReleaseGateApi.Domain.Enums;

namespace ReleaseGateApi.Domain.Services;

public sealed class ReleaseService
{
    private readonly IReleaseRepository _repository;

    public ReleaseService(IReleaseRepository repository)
    {
        _repository = repository;
    }

    public async Task<Release> CreateAsync(
        string serviceName,
        string version,
        string commitSha,
        CancellationToken cancellationToken)
    {
        var release = new Release
        {
            Id = Guid.NewGuid(),
            ServiceName = serviceName.Trim(),
            Version = version.Trim(),
            CommitSha = commitSha.Trim(),
            Status = ReleaseStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _repository.AddAsync(release, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
        return release;
    }

    public Task<IReadOnlyList<Release>> ListAsync(string? serviceName, CancellationToken cancellationToken)
    {
        var filter = string.IsNullOrWhiteSpace(serviceName) ? null : serviceName.Trim();
        return _repository.ListAsync(filter, cancellationToken);
    }

    public Task<Release?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _repository.GetByIdAsync(id, cancellationToken);
    }

    public async Task<Release?> RecordCheckAsync(
        Guid releaseId,
        GateName gateName,
        bool passed,
        string? details,
        CancellationToken cancellationToken)
    {
        var release = await _repository.GetByIdAsync(releaseId, cancellationToken);
        if (release is null)
        {
            return null;
        }

        var checkedAtUtc = NextCheckedAtUtc(release);
        release.Checks.Add(new QualityGateCheck
        {
            Id = Guid.NewGuid(),
            ReleaseId = release.Id,
            GateName = gateName,
            Passed = passed,
            Details = string.IsNullOrWhiteSpace(details) ? null : details.Trim(),
            CheckedAtUtc = checkedAtUtc
        });

        // Status is stored on the release and must be recomputed from the latest check per gate.
        release.Status = ReleaseReadinessEvaluator.Evaluate(release.Checks);
        await _repository.SaveChangesAsync(cancellationToken);
        return release;
    }

    private static DateTime NextCheckedAtUtc(Release release)
    {
        var checkedAtUtc = DateTime.UtcNow;
        if (release.Checks.Count == 0)
        {
            return checkedAtUtc;
        }

        // Two checks can share a clock tick; bump so the later record is unambiguously latest.
        var latestExisting = release.Checks.Max(check => check.CheckedAtUtc);
        return checkedAtUtc <= latestExisting ? latestExisting.AddTicks(1) : checkedAtUtc;
    }
}
