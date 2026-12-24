using Common.Contracts.Auth;
using FluentValidation;

namespace Auth.Api.Validators;

public sealed class LogoutCommandValidator : AbstractValidator<LogoutRequestDto>
{
    public LogoutCommandValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithMessage("Refresh token is required");
    }
}