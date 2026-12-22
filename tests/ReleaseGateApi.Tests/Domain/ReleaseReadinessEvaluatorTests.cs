using ReleaseGateApi.Domain.Entities;
using ReleaseGateApi.Domain.Enums;
using ReleaseGateApi.Domain.Services;

namespace ReleaseGateApi.Tests.Domain;

public sealed class ReleaseReadinessEvaluatorTests
{
    [Fact]
    public void Evaluate_NoChecks_ReturnsPending()
    {
        var status = ReleaseReadinessEvaluator.Evaluate([]);

        Assert.Equal(ReleaseStatus.Pending, status);
    }

    [Fact]
    public void Evaluate_SomeRequiredGatesMissingAndNoneFailed_ReturnsPending()
    {
        var checks = new[]
        {
            Check(GateName.UnitTests, passed: true, minutesAgo: 2)
        };

        var status = ReleaseReadinessEvaluator.Evaluate(checks);

        Assert.Equal(ReleaseStatus.Pending, status);
    }

    [Fact]
    public void Evaluate_AllRequiredGatesPassed_ReturnsReady()
    {
        var checks = new[]
        {
            Check(GateName.UnitTests, passed: true, minutesAgo: 3),
            Check(GateName.SecurityScan, passed: true, minutesAgo: 2),
            Check(GateName.ManualApproval, passed: true, minutesAgo: 1)
        };

        var status = ReleaseReadinessEvaluator.Evaluate(checks);

        Assert.Equal(ReleaseStatus.Ready, status);
    }

    [Theory]
    [InlineData(GateName.UnitTests)]
    [InlineData(GateName.SecurityScan)]
    [InlineData(GateName.ManualApproval)]
    public void Evaluate_AnyRequiredGateFailed_ReturnsBlockedEvenIfOthersPassed(GateName failedGate)
    {
        var checks = ReleaseReadinessEvaluator.RequiredGates
            .Select((gate, index) => Check(gate, passed: gate != failedGate, minutesAgo: 3 - index))
            .ToArray();

        var status = ReleaseReadinessEvaluator.Evaluate(checks);

        Assert.Equal(ReleaseStatus.Blocked, status);
    }

    [Fact]
    public void Evaluate_LatestCheckForGateWins_FailedThenPassedCanReturnReady()
    {
        var checks = new[]
        {
            Check(GateName.UnitTests, passed: false, minutesAgo: 4),
            Check(GateName.UnitTests, passed: true, minutesAgo: 3),
            Check(GateName.SecurityScan, passed: true, minutesAgo: 2),
            Check(GateName.ManualApproval, passed: true, minutesAgo: 1)
        };

        var status = ReleaseReadinessEvaluator.Evaluate(checks);

        Assert.Equal(ReleaseStatus.Ready, status);
    }

    [Fact]
    public void Evaluate_LatestCheckForGateWins_PassedThenFailedReturnsBlocked()
    {
        var checks = new[]
        {
            Check(GateName.UnitTests, passed: true, minutesAgo: 4),
            Check(GateName.SecurityScan, passed: true, minutesAgo: 3),
            Check(GateName.ManualApproval, passed: true, minutesAgo: 2),
            Check(GateName.SecurityScan, passed: false, minutesAgo: 1)
        };

        var status = ReleaseReadinessEvaluator.Evaluate(checks);

        Assert.Equal(ReleaseStatus.Blocked, status);
    }

    private static QualityGateCheck Check(GateName gateName, bool passed, int minutesAgo)
    {
        return new QualityGateCheck
        {
            Id = Guid.NewGuid(),
            ReleaseId = Guid.NewGuid(),
            GateName = gateName,
            Passed = passed,
            CheckedAtUtc = DateTime.UtcNow.AddMinutes(-minutesAgo)
        };
    }
}
