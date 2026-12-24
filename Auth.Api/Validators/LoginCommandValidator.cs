using Common.Contracts.Auth;
using FluentValidation;

namespace Auth.Api.Validators;

public sealed class LoginCommandValidator : AbstractValidator<LoginRequestDto>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("Username is required");
        
        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required");
    }
}