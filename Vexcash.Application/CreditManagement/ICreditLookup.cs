namespace Vexcash.Application.CreditManagement;

public interface ICreditLookup
{
    Task<CreditSmsDetails?> FindDetailsAsync(Guid creditId, CancellationToken cancellationToken);

    Task<Guid?> FindIdByCreditNumberAsync(string creditNumber, CancellationToken cancellationToken);
}
