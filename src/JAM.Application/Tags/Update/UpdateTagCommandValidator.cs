using FluentValidation;


namespace JAM.Application.Tags.Update;

public class UpdateTagCommandValidator : AbstractValidator<UpdateTagCommand>
{
    public UpdateTagCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);

        RuleFor(x => x.Name).NotEmpty().Length(1, 30);

        RuleFor(x => x.Color).NotEmpty().Length(1, 7);
    }
}
