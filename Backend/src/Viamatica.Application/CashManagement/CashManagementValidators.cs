using FluentValidation;
using Viamatica.Domain.CashManagement;

namespace Viamatica.Application.CashManagement;

public sealed class CreateCashRequestValidator : AbstractValidator<CreateCashRequest>
{
    public CreateCashRequestValidator() =>
        RuleFor(x => x.Description).NotEmpty().WithMessage("La descripción de la caja es obligatoria.")
            .MaximumLength(Cash.DescriptionMaxLength).WithMessage($"La descripción no puede superar {Cash.DescriptionMaxLength} caracteres.");
}

public sealed class UpdateCashRequestValidator : AbstractValidator<UpdateCashRequest>
{
    public UpdateCashRequestValidator() =>
        RuleFor(x => x.Description).NotEmpty().WithMessage("La descripción de la caja es obligatoria.")
            .MaximumLength(Cash.DescriptionMaxLength).WithMessage($"La descripción no puede superar {Cash.DescriptionMaxLength} caracteres.");
}

public sealed class CreateTurnRequestValidator : AbstractValidator<CreateTurnRequest>
{
    public CreateTurnRequestValidator()
    {
        RuleFor(x => x.CashId).GreaterThan(0).WithMessage("La caja es obligatoria.");
        RuleFor(x => x.AttentionTypeCode).NotEmpty().WithMessage("El tipo de atención es obligatorio.")
            .Matches("^[A-Z]{2}$").WithMessage("El tipo de atención debe tener 2 letras mayúsculas.");
    }
}

public sealed class FinishAttentionRequestValidator : AbstractValidator<FinishAttentionRequest>
{
    public FinishAttentionRequestValidator() =>
        RuleFor(x => x.Notes).MaximumLength(Attention.NotesMaxLength)
            .WithMessage($"Las observaciones no pueden superar {Attention.NotesMaxLength} caracteres.");
}
