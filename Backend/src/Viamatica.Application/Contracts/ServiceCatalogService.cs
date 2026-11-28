using FluentValidation;
using Viamatica.Application.Common;
using Viamatica.Domain.Common;
using Viamatica.Domain.Contracts;

namespace Viamatica.Application.Contracts;

/// <summary>Catálogo de servicios de internet y formas de pago.</summary>
public sealed class ServiceCatalogService(
    IServiceRepository services,
    IPaymentMethodRepository paymentMethods,
    IContractRepository contracts,
    IServiceCatalogQueries queries,
    IUnitOfWork unitOfWork,
    IValidator<ServiceRequest> serviceValidator,
    IValidator<PaymentMethodRequest> paymentMethodValidator)
{
    public Task<IReadOnlyList<ServiceDto>> GetServicesAsync(CancellationToken cancellationToken = default) =>
        queries.GetServicesAsync(cancellationToken);

    public async Task<Result<ServiceDto>> GetServiceAsync(int id, CancellationToken cancellationToken = default) =>
        await queries.GetServiceAsync(id, cancellationToken) is { } service ? service : Error.NotFound("service");

    public async Task<Result<ServiceDto>> CreateServiceAsync(ServiceRequest request, CancellationToken cancellationToken = default)
    {
        if (await ValidateServiceAsync(request, null, cancellationToken) is { } error)
        {
            return error;
        }

        var service = Service.Create(request.Name, request.Description, request.SpeedMbps, request.Price, request.Devices ?? []);
        services.Add(service);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetServiceAsync(service.Id, cancellationToken);
    }

    public async Task<Result<ServiceDto>> UpdateServiceAsync(int id, ServiceRequest request, CancellationToken cancellationToken = default)
    {
        if (await ValidateServiceAsync(request, id, cancellationToken) is { } error)
        {
            return error;
        }

        var service = await services.GetByIdAsync(id, cancellationToken);
        if (service is null)
        {
            return Error.NotFound("service");
        }

        service.Update(request.Name, request.Description, request.SpeedMbps, request.Price, request.Devices ?? []);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetServiceAsync(id, cancellationToken);
    }

    public async Task<Result> DeleteServiceAsync(int id, CancellationToken cancellationToken = default)
    {
        var service = await services.GetByIdAsync(id, cancellationToken);
        if (service is null)
        {
            return Error.NotFound("service");
        }

        if (await contracts.HasActiveForServiceAsync(id, cancellationToken))
        {
            return Error.Conflict("service.has_active_contracts", "No se puede eliminar un servicio con contratos vigentes.");
        }

        services.Remove(service);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public Task<IReadOnlyList<PaymentMethodDto>> GetPaymentMethodsAsync(CancellationToken cancellationToken = default) =>
        queries.GetPaymentMethodsAsync(cancellationToken);

    public async Task<Result<PaymentMethodDto>> CreatePaymentMethodAsync(PaymentMethodRequest request, CancellationToken cancellationToken = default)
    {
        if (await paymentMethodValidator.ValidateRequestAsync(request, cancellationToken) is { } error)
        {
            return error;
        }

        var paymentMethod = PaymentMethod.Create(request.Description);
        paymentMethods.Add(paymentMethod);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new PaymentMethodDto(paymentMethod.Id, paymentMethod.Description);
    }

    public async Task<Result<PaymentMethodDto>> UpdatePaymentMethodAsync(int id, PaymentMethodRequest request, CancellationToken cancellationToken = default)
    {
        if (await paymentMethodValidator.ValidateRequestAsync(request, cancellationToken) is { } error)
        {
            return error;
        }

        var paymentMethod = await paymentMethods.GetByIdAsync(id, cancellationToken);
        if (paymentMethod is null)
        {
            return Error.NotFound("payment_method");
        }

        paymentMethod.Update(request.Description);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new PaymentMethodDto(paymentMethod.Id, paymentMethod.Description);
    }

    public async Task<Result> DeletePaymentMethodAsync(int id, CancellationToken cancellationToken = default)
    {
        var paymentMethod = await paymentMethods.GetByIdAsync(id, cancellationToken);
        if (paymentMethod is null)
        {
            return Error.NotFound("payment_method");
        }

        paymentMethods.Remove(paymentMethod);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private async Task<Error?> ValidateServiceAsync(ServiceRequest request, int? id, CancellationToken cancellationToken)
    {
        if (await serviceValidator.ValidateRequestAsync(request, cancellationToken) is { } error)
        {
            return error;
        }

        return await services.NameExistsAsync(request.Name.Trim(), id, cancellationToken)
            ? Error.Conflict("service.name.duplicated", "Ya existe un servicio con ese nombre.")
            : null;
    }
}
