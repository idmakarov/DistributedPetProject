using Common.Contracts.Auth;
using FluentValidation;

namespace Auth.Api.Validators;

public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenRequestDto>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithMessage("Refresh token is required");
    }
}