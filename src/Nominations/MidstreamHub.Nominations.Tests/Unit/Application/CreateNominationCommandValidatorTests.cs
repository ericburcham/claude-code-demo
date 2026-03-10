namespace MidstreamHub.Nominations.Tests.Unit.Application;

using MidstreamHub.Nominations.Application.Commands.CreateNomination;
using NUnit.Framework;

[TestFixture]
[Category("Unit")]
public class CreateNominationCommandValidatorTests
{
    private CreateNominationCommandValidator _validator = null!;

    [SetUp]
    public void SetUp()
    {
        _validator = new CreateNominationCommandValidator();
    }

    [Test]
    public void Validate_ValidCommand_IsValid()
    {
        var command = CreateValidCommand();

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.True);
    }

    [Test]
    public void Validate_EmptyContractId_IsInvalid()
    {
        var command = CreateValidCommand();
        command.ContractId = Guid.Empty;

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
    public void Validate_ZeroVolume_IsInvalid()
    {
        var command = CreateValidCommand();
        command.NominatedVolume = 0;

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void Validate_NegativeVolume_IsInvalid()
    {
        var command = CreateValidCommand();
        command.NominatedVolume = -100m;

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void Validate_EmptyUnitOfMeasure_IsInvalid()
    {
        var command = CreateValidCommand();
        command.UnitOfMeasure = string.Empty;

        var result = _validator.Validate(command);

        Assert.That(result.IsValid, Is.False);
    }

    private static CreateNominationCommand CreateValidCommand()
    {
        return new CreateNominationCommand
        {
            ContractId = Guid.NewGuid(),
            ProductCode = "C3",
            NominatedVolume = 1000m,
            UnitOfMeasure = "bbl",
            ScheduledDeliveryDate = DateTime.UtcNow.AddDays(7),
        };
    }
}
