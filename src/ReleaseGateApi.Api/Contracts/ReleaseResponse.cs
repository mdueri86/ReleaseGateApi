using System.Text.Json.Serialization;
using ReleaseGateApi.Domain.Enums;

namespace ReleaseGateApi.Api.Contracts;

public sealed class ReleaseResponse
{
    public Guid Id { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public string Version { get; set; } = string.Empty;

    public string CommitSha { get; set; } = string.Empty;

    public ReleaseStatus Status { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<QualityGateCheckResponse>? Checks { get; set; }
}
