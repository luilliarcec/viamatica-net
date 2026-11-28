using Viamatica.Application.Common;
using Viamatica.Domain.Customers;

namespace Viamatica.Application.Customers;

public sealed record ClientDto(
    int Id,
    string FirstName,
    string LastName,
    string FullName,
    string Identification,
    string Email,
    string PhoneNumber,
    string Address,
    string ReferenceAddress,
    StatusDto Status,
    DateTimeOffset CreatedAt)
{
    public static ClientDto From(Client client) => new(
        client.Id,
        client.FirstName,
        client.LastName,
        client.FullName,
        client.Identification,
        client.Email,
        client.PhoneNumber,
        client.Address,
        client.ReferenceAddress,
        new StatusDto(client.Status, ClientStatus.Describe(client.Status)),
        client.CreatedAt);
}

public sealed record CreateClientRequest(
    string FirstName,
    string LastName,
    string Identification,
    string Email,
    string PhoneNumber,
    string Address,
    string ReferenceAddress);

public sealed record UpdateClientRequest(
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    string Address,
    string ReferenceAddress);

public sealed record ChangeClientStatusRequest(string Status);

public sealed record ClientFilter(int Page = 1, int PageSize = 10, string? Search = null, string? Status = null)
    : PageRequest(Page, PageSize, Search);

public interface IClientQueries
{
    Task<PagedResult<ClientDto>> GetPagedAsync(ClientFilter filter, CancellationToken cancellationToken = default);
}
