using ReleaseGateApi.Api.Contracts;
using ReleaseGateApi.Domain.Entities;

namespace ReleaseGateApi.Api.Mapping;

public static class ReleaseMappings
{
    public static ReleaseResponse ToResponse(Release release, bool includeChecks)
    {
        return new ReleaseResponse
        {
            Id = release.Id,
            ServiceName = release.ServiceName,
            Version = release.Version,
            CommitSha = release.CommitSha,
            Status = release.Status,
            CreatedAtUtc = release.CreatedAtUtc,
            Checks = includeChecks
                ? release.Checks
                    .OrderBy(check => check.CheckedAtUtc)
                    .Select(check => new QualityGateCheckResponse
                    {
                        Id = check.Id,
                        ReleaseId = check.ReleaseId,
                        GateName = check.GateName,
                        Passed = check.Passed,
                        Details = check.Details,
                        CheckedAtUtc = check.CheckedAtUtc
                    })
                    .ToList()
                : null
        };
    }
}
