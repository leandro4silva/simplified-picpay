using Microsoft.EntityFrameworkCore;
using PicPaySimplificado.Application.Interfaces;
using PicPaySimplificado.Domain.Entities;

namespace PicPaySimplificado.Infra.Data.EF.Repositories;

public class UserRepository : IUserRepository
{
    private readonly PicPaySimplificadoDbContext _dbContext;

    public UserRepository(PicPaySimplificadoDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task InsertAsync(User user, CancellationToken cancellationToken)
    {
        await _dbContext.Users.AddAsync(user, cancellationToken);
    }

    public Task<User?> GetByIdAsync(long id, CancellationToken cancellationToken)
        => _dbContext.Users
            .Include(x => x.Wallet)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<User?> GetByIdForUpdateAsync(long id, CancellationToken cancellationToken)
    {
        var provider = _dbContext.Database.ProviderName ?? string.Empty;
        if (!provider.Contains("Npgsql", StringComparison.OrdinalIgnoreCase))
        {
            return await GetByIdAsync(id, cancellationToken);
        }

        // Coluna gerada pela migration é "Id" (PascalCase); "id" sem aspas não existe no Postgres.
        return await _dbContext.Users
            .FromSqlInterpolated($"""SELECT * FROM users WHERE "Id" = {id} FOR UPDATE""")
            .Include(x => x.Wallet)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken)
        => _dbContext.Users.AnyAsync(x => x.Email == email, cancellationToken);

    public Task<bool> ExistsByDocumentAsync(string document, CancellationToken cancellationToken)
        => _dbContext.Users.AnyAsync(x => x.Document == document, cancellationToken);
}
