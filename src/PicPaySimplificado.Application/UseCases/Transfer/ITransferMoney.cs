namespace PicPaySimplificado.Application.UseCases.Transfer;

public interface ITransferMoney
{
    Task<TransferOutput> Handle(
        TransferInput request,
        CancellationToken cancellationToken
    );
}
