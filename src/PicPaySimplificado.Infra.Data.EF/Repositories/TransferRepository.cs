using PicPaySimplificado.Application.Interfaces;
using PicPaySimplificado.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace PicPaySimplificado.Infra.Data.EF.Repositories;

public class TransferRepository : ITransferRepository
{
    private readonly PicPaySimplificadoDbContext _dbContext;

    public TransferRepository(PicPaySimplificadoDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task InsertAsync(Transfer transfer, CancellationToken cancellationToken)
        => _dbContext.Transfers.AddAsync(transfer, cancellationToken).AsTask();

    public async Task<IReadOnlyList<Transfer>> ListByUserIdAsync(long userId, CancellationToken cancellationToken)
        => await _dbContext.Transfers
            .AsNoTracking()
            .Where(x => x.PayerId == userId || x.PayeeId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
}
