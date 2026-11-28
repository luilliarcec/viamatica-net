using FluentValidation;
using Viamatica.Application.Abstractions;
using Viamatica.Application.Common;
using Viamatica.Domain.Common;
using Viamatica.Domain.Contracts;
using Viamatica.Domain.Customers;

namespace Viamatica.Application.Contracts;

/// <summary>Contratación, cambio de servicio, cambio de forma de pago y cancelación.</summary>
public sealed class ContractService(
    IContractRepository contracts,
    IClientRepository clients,
    IServiceRepository services,
    IPaymentMethodRepository paymentMethods,
    IContractQueries queries,
    IUnitOfWork unitOfWork,
    IClock clock,
    IValidator<CreateContractRequest> createValidator)
{
    public Task<PagedResult<ContractDto>> GetPagedAsync(ContractFilter filter, CancellationToken cancellationToken = default) =>
        queries.GetPagedAsync(filter, cancellationToken);

    public async Task<Result<ContractDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await queries.GetByIdAsync(id, cancellationToken) is { } contract ? contract : Error.NotFound("contract");

    public async Task<Result<ContractDto>> CreateAsync(CreateContractRequest request, CancellationToken cancellationToken = default)
    {
        if (await createValidator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var client = await clients.GetByIdAsync(request.ClientId, cancellationToken);
        if (client is null)
        {
            return Error.NotFound("client");
        }

        var service = await services.GetByIdAsync(request.ServiceId, cancellationToken);
        if (service is null)
        {
            return Error.NotFound("service");
        }

        var paymentMethod = await paymentMethods.GetByIdAsync(request.PaymentMethodId, cancellationToken);
        if (paymentMethod is null)
        {
            return Error.NotFound("payment_method");
        }

        if (await contracts.HasActiveForClientAndServiceAsync(client.Id, service.Id, cancellationToken))
        {
            return Error.Conflict("contract.duplicated", "El cliente ya tiene un contrato vigente de ese servicio.");
        }

        var contract = Contract.Create(client, service, paymentMethod, clock.Now);
        contracts.Add(contract);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(contract.Id, cancellationToken);
    }

    /// <summary>Sustituye el contrato actual por uno nuevo (estado REN) con el nuevo servicio y la misma fecha de fin.</summary>
    public async Task<Result<ContractDto>> ChangeServiceAsync(int id, ChangeServiceRequest request, CancellationToken cancellationToken = default)
    {
        var contract = await contracts.GetByIdAsync(id, cancellationToken);
        if (contract is null)
        {
            return Error.NotFound("contract");
        }

        var service = await services.GetByIdAsync(request.ServiceId, cancellationToken);
        if (service is null)
        {
            return Error.NotFound("service");
        }

        if (service.Id != contract.ServiceId && await contracts.HasActiveForClientAndServiceAsync(contract.ClientId, service.Id, cancellationToken))
        {
            return Error.Conflict("contract.duplicated", "El cliente ya tiene un contrato vigente de ese servicio.");
        }

        var renewed = contract.ChangeService(service, clock.Now);
        contracts.Add(renewed);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(renewed.Id, cancellationToken);
    }

    public async Task<Result<ContractDto>> ChangePaymentMethodAsync(int id, ChangePaymentMethodRequest request, CancellationToken cancellationToken = default)
    {
        var contract = await contracts.GetByIdAsync(id, cancellationToken);
        if (contract is null)
        {
            return Error.NotFound("contract");
        }

        var paymentMethod = await paymentMethods.GetByIdAsync(request.PaymentMethodId, cancellationToken);
        if (paymentMethod is null)
        {
            return Error.NotFound("payment_method");
        }

        contract.ChangePaymentMethod(paymentMethod);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<Result<ContractDto>> CancelAsync(int id, CancellationToken cancellationToken = default)
    {
        var contract = await contracts.GetByIdAsync(id, cancellationToken);
        if (contract is null)
        {
            return Error.NotFound("contract");
        }

        contract.Cancel(clock.Now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var contract = await contracts.GetByIdAsync(id, cancellationToken);
        if (contract is null)
        {
            return Error.NotFound("contract");
        }

        contracts.Remove(contract);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
