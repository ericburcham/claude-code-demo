namespace MidstreamHub.Contracts.Tests.Unit.Domain;

using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Domain.Common.ValueObjects;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class ContractTests
{
    [Test]
    public void Constructor_SetsStatusToDraft()
    {
        var contract = CreateDraftContract();

        Assert.That(contract.Status, Is.EqualTo(ContractStatus.Draft));
    }

    [Test]
    public void Activate_WhenDraft_SetsStatusToActive()
    {
        var contract = CreateDraftContract();

        contract.Activate();

        Assert.That(contract.Status, Is.EqualTo(ContractStatus.Active));
    }

    [Test]
    public void Activate_WhenNotDraft_ThrowsInvalidOperationException()
    {
        var contract = CreateDraftContract();
        contract.Activate();

        Assert.Throws<InvalidOperationException>(() => contract.Activate());
    }

    [Test]
    public void Suspend_WhenActive_SetsStatusToSuspended()
    {
        var contract = CreateDraftContract();
        contract.Activate();

        contract.Suspend();

        Assert.That(contract.Status, Is.EqualTo(ContractStatus.Suspended));
    }

    [Test]
    public void Suspend_WhenNotActive_ThrowsInvalidOperationException()
    {
        var contract = CreateDraftContract();

        Assert.Throws<InvalidOperationException>(() => contract.Suspend());
    }

    [Test]
    public void IsEffective_WhenActiveAndWithinDateRange_ReturnsTrue()
    {
        var contract = CreateDraftContract();
        contract.Activate();

        var result = contract.IsEffective(new DateTime(2025, 6, 15));

        Assert.That(result, Is.True);
    }

    [Test]
    public void IsEffective_WhenActiveButOutsideDateRange_ReturnsFalse()
    {
        var contract = CreateDraftContract();
        contract.Activate();

        var result = contract.IsEffective(new DateTime(2026, 6, 15));

        Assert.That(result, Is.False);
    }

    [Test]
    public void IsEffective_WhenNotActive_ReturnsFalse()
    {
        var contract = CreateDraftContract();

        var result = contract.IsEffective(new DateTime(2025, 6, 15));

        Assert.That(result, Is.False);
    }

    private static Contract CreateDraftContract()
    {
        var volume = new Volume(1000m, new UnitOfMeasure("bbl", "Barrels", 1.0m));
        return new Contract
        {
            Id = Guid.NewGuid(),
            ContractNumber = "CTR-2025-001",
            CounterpartyId = Guid.NewGuid(),
            ProductCode = "C3",
            ContractType = ContractType.Supply,
            EffectiveDate = new DateTime(2025, 1, 1),
            ExpirationDate = new DateTime(2025, 12, 31),
            MaxVolume = volume,
        };
    }
}
