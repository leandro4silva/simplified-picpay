using PicPaySimplificado.Domain.Entities;

namespace PicPaySimplificado.Application.Interfaces;

public interface IUserRepository
{
    Task InsertAsync(User user, CancellationToken cancellationToken);
    Task<User?> GetByIdAsync(long id, CancellationToken cancellationToken);
    Task<User?> GetByIdForUpdateAsync(long id, CancellationToken cancellationToken);
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken);
    Task<bool> ExistsByDocumentAsync(string document, CancellationToken cancellationToken);
}
