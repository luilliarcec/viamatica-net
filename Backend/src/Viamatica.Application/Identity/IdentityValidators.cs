using FluentValidation;
using Viamatica.Application.Common;
using Viamatica.Domain.Common.ValueObjects;
using Viamatica.Domain.Identity;

namespace Viamatica.Application.Identity;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Username).NotEmpty().WithMessage("El nombre de usuario es obligatorio.")
            .MaximumLength(Username.MaxLength).WithMessage($"El nombre de usuario no puede superar {Username.MaxLength} caracteres.");
        RuleFor(x => x.Password).NotEmpty().WithMessage("La contraseña es obligatoria.")
            .MaximumLength(PasswordPolicy.MaxLength).WithMessage($"La contraseña no puede superar {PasswordPolicy.MaxLength} caracteres.");
    }
}

public sealed class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator() => RuleFor(x => x.Email).Satisfies(EmailAddress.Validate);
}

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage("El token de recuperación es obligatorio.");
        RuleFor(x => x.NewPassword).Satisfies(PasswordPolicy.Validate);
    }
}

public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.Username).Satisfies(Username.Validate);
        RuleFor(x => x.Password).Satisfies(PasswordPolicy.Validate);
        RuleFor(x => x.Email).Satisfies(EmailAddress.Validate);
        RuleFor(x => x.Identification).Satisfies(Identification.Validate);
        RuleFor(x => x.FirstName).Satisfies(v => PersonName.Validate(v, "Los nombres"));
        RuleFor(x => x.LastName).Satisfies(v => PersonName.Validate(v, "Los apellidos"));
        RuleFor(x => x.RoleId).GreaterThan(0).WithMessage("El rol es obligatorio.");
    }
}

public sealed class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.Email).Satisfies(EmailAddress.Validate);
        RuleFor(x => x.Identification).Satisfies(Identification.Validate);
        RuleFor(x => x.FirstName).Satisfies(v => PersonName.Validate(v, "Los nombres"));
        RuleFor(x => x.LastName).Satisfies(v => PersonName.Validate(v, "Los apellidos"));
        RuleFor(x => x.RoleId).GreaterThan(0).WithMessage("El rol es obligatorio.");
    }
}

public sealed class ChangeUserStatusRequestValidator : AbstractValidator<ChangeUserStatusRequest>
{
    public ChangeUserStatusRequestValidator() =>
        RuleFor(x => x.Status).Must(UserStatus.Assignable.Contains).WithMessage("El estado debe ser ACT, INA o BLO.");
}
