using ReleaseGateApi.Domain.Enums;

namespace ReleaseGateApi.Domain.Entities;

public sealed class Release
{
    public Guid Id { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public string Version { get; set; } = string.Empty;

    public string CommitSha { get; set; } = string.Empty;

    public ReleaseStatus Status { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public List<QualityGateCheck> Checks { get; set; } = [];
}
