namespace MidstreamHub.Accounting.Tests.Unit.Domain;

using MidstreamHub.Accounting.Domain.Entities;
using MidstreamHub.Accounting.Domain.Enums;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class BalancePeriodTests
{
    [Test]
    public void Constructor_SetsStatusToPending()
    {
        var bp = CreateBalancePeriod(1000m, 1000m);

        Assert.That(bp.Status, Is.EqualTo(BalancePeriodStatus.Pending));
    }

    [Test]
    public void Constructor_CalculatesVariance()
    {
        var bp = CreateBalancePeriod(1000m, 980m);

        Assert.That(bp.Variance, Is.EqualTo(-20m));
    }

    [Test]
    public void Constructor_CalculatesVariancePercent()
    {
        var bp = CreateBalancePeriod(1000m, 980m);

        Assert.That(bp.VariancePercent, Is.EqualTo(-2.0m));
    }

    [Test]
    public void Constructor_ZeroPlannedVolume_VariancePercentIsZero()
    {
        var bp = CreateBalancePeriod(0m, 100m);

        Assert.That(bp.VariancePercent, Is.EqualTo(0m));
    }

    [Test]
    public void Reconcile_WithinThreshold_SetsStatusToReconciled()
    {
        var bp = CreateBalancePeriod(1000m, 990m);

        bp.Reconcile(2.0m);

        Assert.That(bp.Status, Is.EqualTo(BalancePeriodStatus.Reconciled));
    }

    [Test]
    public void Reconcile_ExceedsThreshold_SetsStatusToAdjustmentRequired()
    {
        var bp = CreateBalancePeriod(1000m, 950m);

        bp.Reconcile(2.0m);

        Assert.That(bp.Status, Is.EqualTo(BalancePeriodStatus.AdjustmentRequired));
    }

    [Test]
    public void Reconcile_AtExactThreshold_SetsStatusToReconciled()
    {
        var bp = CreateBalancePeriod(1000m, 980m);

        bp.Reconcile(2.0m);

        Assert.That(bp.Status, Is.EqualTo(BalancePeriodStatus.Reconciled));
    }

    [Test]
    public void Reconcile_NegativeVarianceWithinThreshold_SetsReconciled()
    {
        var bp = CreateBalancePeriod(1000m, 1010m);

        bp.Reconcile(2.0m);

        Assert.That(bp.Status, Is.EqualTo(BalancePeriodStatus.Reconciled));
    }

    [Test]
    public void Reconcile_FromReconciled_ThrowsInvalidOperationException()
    {
        var bp = CreateBalancePeriod(1000m, 1000m);
        bp.Reconcile(2.0m);

        Assert.Throws<InvalidOperationException>(() => bp.Reconcile(2.0m));
    }

    [Test]
    public void ApplyAdjustment_FromAdjustmentRequired_SetsStatusToAdjusted()
    {
        var bp = CreateBalancePeriod(1000m, 900m);
        bp.Reconcile(2.0m);

        bp.ApplyAdjustment(100m, "Auto-correction");

        Assert.That(bp.Status, Is.EqualTo(BalancePeriodStatus.Adjusted));
        Assert.That(bp.AdjustmentVolumeAmount, Is.EqualTo(100m));
        Assert.That(bp.AdjustmentReason, Is.EqualTo("Auto-correction"));
    }

    [Test]
    public void ApplyAdjustment_FromPending_ThrowsInvalidOperationException()
    {
        var bp = CreateBalancePeriod(1000m, 900m);

        Assert.Throws<InvalidOperationException>(() => bp.ApplyAdjustment(100m, "reason"));
    }

    [Test]
    public void ApplyAdjustment_FromReconciled_ThrowsInvalidOperationException()
    {
        var bp = CreateBalancePeriod(1000m, 1000m);
        bp.Reconcile(2.0m);

        Assert.Throws<InvalidOperationException>(() => bp.ApplyAdjustment(0m, "reason"));
    }

    private static BalancePeriod CreateBalancePeriod(decimal planned, decimal actual)
    {
        var variance = actual - planned;
        var variancePercent = planned != 0 ? (variance / planned) * 100 : 0m;

        return new BalancePeriod
        {
            Id = Guid.NewGuid(),
            PeriodStart = DateTime.Now.AddDays(-1),
            PeriodEnd = DateTime.Now,
            NominationId = Guid.NewGuid(),
            MovementId = Guid.NewGuid(),
            PlannedVolumeAmount = planned,
            ActualVolumeAmount = actual,
            UnitOfMeasure = "bbl",
            Variance = variance,
            VariancePercent = variancePercent,
        };
    }
}
