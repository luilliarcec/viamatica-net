using Viamatica.Domain.Common;

namespace Viamatica.Domain.Contracts;

public interface IServiceRepository : IRepository<Service, int>
{
    Task<bool> NameExistsAsync(string name, int? excludingId, CancellationToken cancellationToken = default);
}

public interface IPaymentMethodRepository : IRepository<PaymentMethod, int>;

public interface IContractRepository : IRepository<Contract, int>
{
    Task<bool> HasActiveForClientAsync(int clientId, CancellationToken cancellationToken = default);

    Task<bool> HasActiveForClientAndServiceAsync(int clientId, int serviceId, CancellationToken cancellationToken = default);

    Task<bool> HasActiveForServiceAsync(int serviceId, CancellationToken cancellationToken = default);
}

public interface IPaymentRepository : IRepository<Payment, int>;
