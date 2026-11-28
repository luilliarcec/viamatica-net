using FluentValidation;
using Viamatica.Application.Abstractions;
using Viamatica.Application.Common;
using Viamatica.Domain.Common;
using Viamatica.Domain.Common.ValueObjects;
using Viamatica.Domain.Contracts;
using Viamatica.Domain.Customers;

namespace Viamatica.Application.Customers;

/// <summary>Registro único, mantenimiento y carga masiva de clientes.</summary>
public sealed class ClientService(
    IClientRepository clients,
    IContractRepository contracts,
    IClientQueries queries,
    IUnitOfWork unitOfWork,
    ISpreadsheetReader spreadsheetReader,
    IValidator<CreateClientRequest> createValidator,
    IValidator<UpdateClientRequest> updateValidator,
    IValidator<ChangeClientStatusRequest> statusValidator)
{
    public Task<PagedResult<ClientDto>> GetPagedAsync(ClientFilter filter, CancellationToken cancellationToken = default) =>
        queries.GetPagedAsync(filter, cancellationToken);

    public async Task<Result<ClientDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var client = await clients.GetByIdAsync(id, cancellationToken);
        return client is null ? Error.NotFound("client") : ClientDto.From(client);
    }

    public async Task<Result<ClientDto>> GetByIdentificationAsync(string identification, CancellationToken cancellationToken = default)
    {
        var client = await clients.GetByIdentificationAsync(identification.Trim(), cancellationToken);
        return client is null ? Error.NotFound("client") : ClientDto.From(client);
    }

    public async Task<Result<ClientDto>> CreateAsync(CreateClientRequest request, CancellationToken cancellationToken = default)
    {
        var created = await CreateCoreAsync(request, cancellationToken);
        return created.IsSuccess ? ClientDto.From(created.Value) : created.Error!;
    }

    public async Task<Result<ClientDto>> UpdateAsync(int id, UpdateClientRequest request, CancellationToken cancellationToken = default)
    {
        if (await updateValidator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var client = await clients.GetByIdAsync(id, cancellationToken);
        if (client is null)
        {
            return Error.NotFound("client");
        }

        client.Update(
            PersonName.Create(request.FirstName, "firstName", "Los nombres"),
            PersonName.Create(request.LastName, "lastName", "Los apellidos"),
            EmailAddress.Create(request.Email),
            PhoneNumber.Create(request.PhoneNumber),
            AddressLine.Create(request.Address, "address", "La dirección"),
            AddressLine.Create(request.ReferenceAddress, "referenceAddress", "La referencia de la dirección"));

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ClientDto.From(client);
    }

    public async Task<Result> ChangeStatusAsync(int id, ChangeClientStatusRequest request, CancellationToken cancellationToken = default)
    {
        if (await statusValidator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var client = await clients.GetByIdAsync(id, cancellationToken);
        if (client is null)
        {
            return Error.NotFound("client");
        }

        client.ChangeStatus(request.Status);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var client = await clients.GetByIdAsync(id, cancellationToken);
        if (client is null)
        {
            return Error.NotFound("client");
        }

        if (await contracts.HasActiveForClientAsync(id, cancellationToken))
        {
            return Error.Conflict("client.has_active_contract", "No se puede eliminar un cliente con un contrato vigente.");
        }

        clients.Remove(client);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    /// <summary>
    /// Carga masiva desde .xlsx o .csv. Columnas (en español o inglés): nombres/firstName, apellidos/lastName, identificacion/identification,
    /// correo/email, telefono/phoneNumber, direccion/address, referencia/referenceAddress.
    /// </summary>
    public async Task<Result<BulkUploadResult>> BulkCreateAsync(UploadedFile file, CancellationToken cancellationToken = default)
    {
        if (BulkRows.ValidateFile(file) is { } fileError)
        {
            return fileError;
        }

        var rows = spreadsheetReader.Read(file);
        return await BulkRows.ProcessAsync(rows, async row =>
        {
            var request = new CreateClientRequest(
                row.Get("nombres", "firstname"),
                row.Get("apellidos", "lastname"),
                row.Get("identificacion", "identification"),
                row.Get("correo", "email"),
                row.Get("telefono", "phonenumber"),
                row.Get("direccion", "address"),
                row.Get("referencia", "referenceaddress"));

            return await CreateCoreAsync(request, cancellationToken);
        });
    }

    private async Task<Result<Client>> CreateCoreAsync(CreateClientRequest request, CancellationToken cancellationToken)
    {
        if (await createValidator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        if (await clients.IdentificationExistsAsync(request.Identification.Trim(), cancellationToken))
        {
            return Error.Conflict("client.identification.duplicated", "Ya existe un cliente registrado con esa identificación.");
        }

        var client = Client.Register(
            PersonName.Create(request.FirstName, "firstName", "Los nombres"),
            PersonName.Create(request.LastName, "lastName", "Los apellidos"),
            Identification.Create(request.Identification),
            EmailAddress.Create(request.Email),
            PhoneNumber.Create(request.PhoneNumber),
            AddressLine.Create(request.Address, "address", "La dirección"),
            AddressLine.Create(request.ReferenceAddress, "referenceAddress", "La referencia de la dirección"));

        clients.Add(client);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return client;
    }
}
