namespace PicPaySimplificado.Application.UseCases.Transfer.ListUserTransfers;

public interface IListUserTransfers
{
    Task<IReadOnlyList<TransferHistoryItemOutput>> Handle(
        ListUserTransfersInput input,
        CancellationToken cancellationToken
    );
}
