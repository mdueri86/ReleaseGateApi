using ReleaseGateApi.Domain.Enums;

namespace ReleaseGateApi.Domain.Entities;

public sealed class QualityGateCheck
{
    public Guid Id { get; set; }

    public Guid ReleaseId { get; set; }

    public GateName GateName { get; set; }

    public bool Passed { get; set; }

    public string? Details { get; set; }

    public DateTime CheckedAtUtc { get; set; }

    public Release? Release { get; set; }
}
