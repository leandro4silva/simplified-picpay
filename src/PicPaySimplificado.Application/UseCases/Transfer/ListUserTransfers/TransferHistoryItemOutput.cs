namespace PicPaySimplificado.Application.UseCases.Transfer.ListUserTransfers;

public class TransferHistoryItemOutput
{
    public long TransferId { get; init; }
    public long PayerId { get; init; }
    public long PayeeId { get; init; }
    public decimal Value { get; init; }
    public DateTime CreatedAt { get; init; }
}
