using FluentValidation;


namespace JAM.Application.Commands.Tags.Update;

public class UpdateTagCommandValidator : AbstractValidator<UpdateTagCommand>
{
    public UpdateTagCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().Length(1, 30);
    }
}
