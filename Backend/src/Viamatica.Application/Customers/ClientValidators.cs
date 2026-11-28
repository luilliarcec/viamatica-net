using FluentValidation;
using Viamatica.Application.Common;
using Viamatica.Domain.Common.ValueObjects;
using Viamatica.Domain.Customers;

namespace Viamatica.Application.Customers;

public sealed class CreateClientRequestValidator : AbstractValidator<CreateClientRequest>
{
    public CreateClientRequestValidator()
    {
        RuleFor(x => x.FirstName).Satisfies(v => PersonName.Validate(v, "Los nombres"));
        RuleFor(x => x.LastName).Satisfies(v => PersonName.Validate(v, "Los apellidos"));
        RuleFor(x => x.Identification).Satisfies(Identification.Validate);
        RuleFor(x => x.Email).Satisfies(EmailAddress.Validate);
        RuleFor(x => x.PhoneNumber).Satisfies(PhoneNumber.Validate);
        RuleFor(x => x.Address).Satisfies(v => AddressLine.Validate(v, "La dirección"));
        RuleFor(x => x.ReferenceAddress).Satisfies(v => AddressLine.Validate(v, "La referencia de la dirección"));
    }
}

public sealed class UpdateClientRequestValidator : AbstractValidator<UpdateClientRequest>
{
    public UpdateClientRequestValidator()
    {
        RuleFor(x => x.FirstName).Satisfies(v => PersonName.Validate(v, "Los nombres"));
        RuleFor(x => x.LastName).Satisfies(v => PersonName.Validate(v, "Los apellidos"));
        RuleFor(x => x.Email).Satisfies(EmailAddress.Validate);
        RuleFor(x => x.PhoneNumber).Satisfies(PhoneNumber.Validate);
        RuleFor(x => x.Address).Satisfies(v => AddressLine.Validate(v, "La dirección"));
        RuleFor(x => x.ReferenceAddress).Satisfies(v => AddressLine.Validate(v, "La referencia de la dirección"));
    }
}

public sealed class ChangeClientStatusRequestValidator : AbstractValidator<ChangeClientStatusRequest>
{
    public ChangeClientStatusRequestValidator() =>
        RuleFor(x => x.Status).Must(s => s is ClientStatus.Active or ClientStatus.Inactive).WithMessage("El estado debe ser ACT o INA.");
}
