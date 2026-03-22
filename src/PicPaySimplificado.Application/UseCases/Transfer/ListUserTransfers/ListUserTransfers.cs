using PicPaySimplificado.Application.Interfaces;
using PicPaySimplificado.Domain.Exceptions;

namespace PicPaySimplificado.Application.UseCases.Transfer.ListUserTransfers;

public class ListUserTransfers : IListUserTransfers
{
    private readonly IUserRepository _userRepository;
    private readonly ITransferRepository _transferRepository;

    public ListUserTransfers(
        IUserRepository userRepository,
        ITransferRepository transferRepository
    )
    {
        _userRepository = userRepository;
        _transferRepository = transferRepository;
    }

    public async Task<IReadOnlyList<TransferHistoryItemOutput>> Handle(
        ListUserTransfersInput input,
        CancellationToken cancellationToken
    )
    {
        var user = await _userRepository.GetByIdAsync(input.UserId, cancellationToken);
        if (user is null)
        {
            throw new NotFoundException("Usuário não encontrado.");
        }

        var transfers = await _transferRepository.ListByUserIdAsync(input.UserId, cancellationToken);
        return transfers
            .Select(x => new TransferHistoryItemOutput
            {
                TransferId = x.Id,
                PayerId = x.PayerId,
                PayeeId = x.PayeeId,
                Value = x.Value,
                CreatedAt = x.CreatedAt
            })
            .ToList();
    }
}
