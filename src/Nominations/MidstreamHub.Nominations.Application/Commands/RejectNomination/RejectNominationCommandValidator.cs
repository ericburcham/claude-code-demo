namespace MidstreamHub.Nominations.Application.Commands.RejectNomination;

using FluentValidation;

public class RejectNominationCommandValidator : AbstractValidator<RejectNominationCommand>
{
    public RejectNominationCommandValidator()
    {
        RuleFor(x => x.NominationId)
            .NotEmpty();

        RuleFor(x => x.Reason)
            .NotEmpty()
            .MaximumLength(500);
    }
}
