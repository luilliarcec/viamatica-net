using FluentValidation;
using Viamatica.Application.Abstractions;
using Viamatica.Application.Common;
using Viamatica.Domain.Common;
using Viamatica.Domain.Contracts;

namespace Viamatica.Application.Contracts;

/// <summary>Registro de pagos de contratos activos.</summary>
public sealed class PaymentService(
    IPaymentRepository payments,
    IContractRepository contracts,
    IPaymentMethodRepository paymentMethods,
    IPaymentQueries queries,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock,
    IValidator<RegisterPaymentRequest> registerValidator)
{
    public Task<PagedResult<PaymentDto>> GetPagedAsync(PaymentFilter filter, CancellationToken cancellationToken = default) =>
        queries.GetPagedAsync(filter, cancellationToken);

    public async Task<Result<PaymentDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await queries.GetByIdAsync(id, cancellationToken) is { } payment ? payment : Error.NotFound("payment");

    public async Task<Result<PaymentDto>> RegisterAsync(RegisterPaymentRequest request, CancellationToken cancellationToken = default)
    {
        if (await registerValidator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var contract = await contracts.GetByIdAsync(request.ContractId, cancellationToken);
        if (contract is null)
        {
            return Error.NotFound("contract");
        }

        if (request.PaymentMethodId is int paymentMethodId && await paymentMethods.GetByIdAsync(paymentMethodId, cancellationToken) is null)
        {
            return Error.NotFound("payment_method");
        }

        var payment = Payment.Register(contract, request.Amount, request.PaymentMethodId, request.Reference, currentUser.Id, clock.Now);
        payments.Add(payment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(payment.Id, cancellationToken);
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var payment = await payments.GetByIdAsync(id, cancellationToken);
        if (payment is null)
        {
            return Error.NotFound("payment");
        }

        payments.Remove(payment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
