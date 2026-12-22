using ReleaseGateApi.Domain.Entities;
using ReleaseGateApi.Domain.Enums;

namespace ReleaseGateApi.Domain.Services;

/// <summary>
/// Pure readiness rules. Controllers stay free of this logic so the
/// Pending / Ready / Blocked transitions can be unit-tested directly.
/// </summary>
public static class ReleaseReadinessEvaluator
{
    public static readonly GateName[] RequiredGates =
    [
        GateName.UnitTests,
        GateName.SecurityScan,
        GateName.ManualApproval
    ];

    public static ReleaseStatus Evaluate(IEnumerable<QualityGateCheck> checks)
    {
        var latestByGate = GetLatestChecks(checks);

        // A single failed latest check blocks the release even when other gates passed.
        if (RequiredGates.Any(gate => latestByGate.TryGetValue(gate, out var check) && !check.Passed))
        {
            return ReleaseStatus.Blocked;
        }

        var allRequiredGatesPassed = RequiredGates.All(gate =>
            latestByGate.TryGetValue(gate, out var check) && check.Passed);

        return allRequiredGatesPassed ? ReleaseStatus.Ready : ReleaseStatus.Pending;
    }

    public static IReadOnlyDictionary<GateName, QualityGateCheck> GetLatestChecks(IEnumerable<QualityGateCheck> checks)
    {
        return checks
            .GroupBy(check => check.GateName)
            .ToDictionary(
                group => group.Key,
                group => group
                    .OrderBy(check => check.CheckedAtUtc)
                    .ThenBy(check => check.Id)
                    .Last());
    }
}
