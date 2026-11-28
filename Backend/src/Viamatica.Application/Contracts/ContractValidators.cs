using FluentValidation;
using Viamatica.Domain.Contracts;

namespace Viamatica.Application.Contracts;

public sealed class ServiceRequestValidator : AbstractValidator<ServiceRequest>
{
    public ServiceRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("El nombre del servicio es obligatorio.")
            .MaximumLength(Service.NameMaxLength).WithMessage($"El nombre no puede superar {Service.NameMaxLength} caracteres.");
        RuleFor(x => x.Description).NotEmpty().WithMessage("La descripción del servicio es obligatoria.")
            .MaximumLength(Service.DescriptionMaxLength).WithMessage($"La descripción no puede superar {Service.DescriptionMaxLength} caracteres.");
        RuleFor(x => x.SpeedMbps).GreaterThan(0).WithMessage("La velocidad debe ser mayor que 0 Mbps.");
        RuleFor(x => x.Price).GreaterThan(0).WithMessage("El precio debe ser mayor que 0.")
            .PrecisionScale(10, 2, ignoreTrailingZeros: true).WithMessage("El precio admite máximo 2 decimales.");
        RuleForEach(x => x.Devices).NotEmpty().WithMessage("El nombre del equipo no puede estar vacío.")
            .MaximumLength(Service.DeviceNameMaxLength).WithMessage($"El nombre del equipo no puede superar {Service.DeviceNameMaxLength} caracteres.");
    }
}

public sealed class PaymentMethodRequestValidator : AbstractValidator<PaymentMethodRequest>
{
    public PaymentMethodRequestValidator() =>
        RuleFor(x => x.Description).NotEmpty().WithMessage("La descripción es obligatoria.")
            .MaximumLength(PaymentMethod.DescriptionMaxLength).WithMessage($"La descripción no puede superar {PaymentMethod.DescriptionMaxLength} caracteres.");
}

public sealed class CreateContractRequestValidator : AbstractValidator<CreateContractRequest>
{
    public CreateContractRequestValidator()
    {
        RuleFor(x => x.ClientId).GreaterThan(0).WithMessage("El cliente es obligatorio.");
        RuleFor(x => x.ServiceId).GreaterThan(0).WithMessage("El servicio es obligatorio.");
        RuleFor(x => x.PaymentMethodId).GreaterThan(0).WithMessage("La forma de pago es obligatoria.");
    }
}

public sealed class RegisterPaymentRequestValidator : AbstractValidator<RegisterPaymentRequest>
{
    public RegisterPaymentRequestValidator()
    {
        RuleFor(x => x.ContractId).GreaterThan(0).WithMessage("El contrato es obligatorio.");
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("El monto debe ser mayor que 0.")
            .PrecisionScale(10, 2, ignoreTrailingZeros: true).WithMessage("El monto admite máximo 2 decimales.");
        RuleFor(x => x.Reference).MaximumLength(Payment.ReferenceMaxLength)
            .WithMessage($"La referencia no puede superar {Payment.ReferenceMaxLength} caracteres.");
    }
}
