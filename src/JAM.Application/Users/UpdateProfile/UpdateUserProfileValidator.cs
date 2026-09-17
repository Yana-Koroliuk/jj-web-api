using FluentValidation;

namespace JAM.Application.Users.UpdateProfile;

public class UpdateUserProfileValidator : AbstractValidator<UpdateUserProfileCommand>
{
    public UpdateUserProfileValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().Length(1, 64);

        RuleFor(x => x.LastName).NotEmpty().Length(1, 64);

        RuleFor(x => x.Username).NotEmpty();

        RuleFor(x => x.Email).NotEmpty().EmailAddress();
    }
}
