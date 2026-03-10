namespace MidstreamHub.Contracts.Tests.Unit.Application;

using MidstreamHub.Contracts.Application.Commands.CreateContract;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class CreateContractCommandValidatorTests
{
    private CreateContractCommandValidator _validator = null!;

    [SetUp]
    public void SetUp()
    {
        _validator = new CreateContractCommandValidator();
    }

    [Test]
    public void Validate_ValidCommand_IsValid()
    {
        var command = CreateValidCommand();

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.True);
    }

    [Test]
    public void Validate_EmptyContractNumber_IsInvalid()
    {
        var command = CreateValidCommand();
        command.ContractNumber = string.Empty;

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void Validate_EmptyCounterpartyId_IsInvalid()
    {
        var command = CreateValidCommand();
        command.CounterpartyId = Guid.Empty;

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void Validate_EmptyProductCode_IsInvalid()
    {
        var command = CreateValidCommand();
        command.ProductCode = string.Empty;

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void Validate_ExpirationBeforeEffective_IsInvalid()
    {
        var command = CreateValidCommand();
        command.ExpirationDate = command.EffectiveDate.AddDays(-1);

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void Validate_ZeroMaxVolume_IsInvalid()
    {
        var command = CreateValidCommand();
        command.MaxVolume = 0;

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void Validate_InvalidContractType_IsInvalid()
    {
        var command = CreateValidCommand();
        command.ContractType = "InvalidType";

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors[0].ErrorMessage, Does.Contain("ContractType must be one of"));
    }

    private static CreateContractCommand CreateValidCommand()
    {
        return new CreateContractCommand
        {
            ContractNumber = "CTR-2025-001",
            CounterpartyId = Guid.NewGuid(),
            ProductCode = "C3",
            ContractType = "Supply",
            EffectiveDate = new DateTime(2025, 1, 1),
            ExpirationDate = new DateTime(2025, 12, 31),
            MaxVolume = 1000m,
            UnitOfMeasure = "bbl",
        };
    }
}
