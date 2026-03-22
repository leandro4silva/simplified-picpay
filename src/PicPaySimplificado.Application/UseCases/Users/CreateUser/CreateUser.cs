using PicPaySimplificado.Application.Exceptions;
using PicPaySimplificado.Application.Interfaces;
using PicPaySimplificado.Domain.Entities;

namespace PicPaySimplificado.Application.UseCases.Users.CreateUser;

public class CreateUser : ICreateUser
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateUser(IUserRepository userRepository, IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<CreateUserOutput> Handle(
        CreateUserInput request,
        CancellationToken cancellationToken
    )
    {
        if (await _userRepository.ExistsByEmailAsync(request.Email.Trim().ToLowerInvariant(), cancellationToken))
        {
            throw new ConflictException("E-mail já cadastrado.");
        }

        var normalizedDocument = new string(request.Document.Where(char.IsDigit).ToArray());
        if (await _userRepository.ExistsByDocumentAsync(normalizedDocument, cancellationToken))
        {
            throw new ConflictException("CPF/CNPJ já cadastrado.");
        }

        var user = new User(
            request.FullName,
            request.Document,
            request.Email,
            request.Password,
            request.UserType
        );

        if (request.InitialBalance > 0)
        {
            user.Wallet.Credit(request.InitialBalance);
        }

        await _userRepository.InsertAsync(user, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return new CreateUserOutput
        {
            Id = user.Id,
            FullName = user.FullName,
            Document = user.Document,
            Email = user.Email,
            Balance = user.Wallet.Balance
        };
    }
}
