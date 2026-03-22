using PicPaySimplificado.Domain.Entities;

namespace PicPaySimplificado.Application.Interfaces;

public interface ITransferRepository
{
    Task InsertAsync(Transfer transfer, CancellationToken cancellationToken);
    Task<IReadOnlyList<Transfer>> ListByUserIdAsync(long userId, CancellationToken cancellationToken);
}
