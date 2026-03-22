using PicPaySimplificado.Application.Exceptions;
using PicPaySimplificado.Application.Interfaces;
using PicPaySimplificado.Domain.Entities;
using PicPaySimplificado.Domain.Exceptions;
using System.Collections.Concurrent;

namespace PicPaySimplificado.Application.UseCases.Transfer;

public class TransferMoney : ITransferMoney
{
    private static readonly ConcurrentDictionary<long, SemaphoreSlim> PayerLocks = new();

    private readonly IUserRepository _userRepository;
    private readonly ITransferRepository _transferRepository;
    private readonly IAuthorizationGateway _authorizationGateway;
    private readonly INotificationDispatcher _notificationDispatcher;
    private readonly IUnitOfWork _unitOfWork;

    public TransferMoney(
        IUserRepository userRepository,
        ITransferRepository transferRepository,
        IAuthorizationGateway authorizationGateway,
        INotificationDispatcher notificationDispatcher,
        IUnitOfWork unitOfWork
    )
    {
        _userRepository = userRepository;
        _transferRepository = transferRepository;
        _authorizationGateway = authorizationGateway;
        _notificationDispatcher = notificationDispatcher;
        _unitOfWork = unitOfWork;
    }

    public async Task<TransferOutput> Handle(
        TransferInput request,
        CancellationToken cancellationToken
    )
    {
        var payerLock = PayerLocks.GetOrAdd(request.Payer, _ => new SemaphoreSlim(1, 1));
        await payerLock.WaitAsync(cancellationToken);
        try
        {
            await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var payer = await _userRepository.GetByIdForUpdateAsync(request.Payer, cancellationToken)
                            ?? throw new NotFoundException("Pagador não encontrado.");
                var payee = await _userRepository.GetByIdAsync(request.Payee, cancellationToken)
                            ?? throw new NotFoundException("Recebedor não encontrado.");

                if (!payer.CanSendMoney())
                {
                    throw new EntityValidationException("Lojista não pode enviar transferências.");
                }

                if (!await _authorizationGateway.IsAuthorizedAsync(cancellationToken))
                {
                    throw new BusinessException("Transferência não autorizada pelo serviço externo.");
                }

                payer.Wallet.Debit(request.Value);
                payee.Wallet.Credit(request.Value);

                var transfer = new Domain.Entities.Transfer(request.Value, payer.Id, payee.Id);
                await _transferRepository.InsertAsync(transfer, cancellationToken);

                await _unitOfWork.CommitAsync(cancellationToken);
                await _notificationDispatcher.EnqueueAsync(
                    payee.Id,
                    $"Voce recebeu R$ {transfer.Value:F2}.",
                    cancellationToken
                );

                return new TransferOutput
                {
                    TransferId = transfer.Id,
                    Value = transfer.Value,
                    Payer = transfer.PayerId,
                    Payee = transfer.PayeeId,
                    CreatedAt = transfer.CreatedAt
                };
            }
            catch
            {
                await _unitOfWork.RollbackAsync(cancellationToken);
                throw;
            }
        }
        finally
        {
            payerLock.Release();
        }
    }
}
