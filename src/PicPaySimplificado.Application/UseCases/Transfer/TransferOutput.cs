namespace PicPaySimplificado.Application.UseCases.Transfer;

public class TransferOutput
{
    public long TransferId { get; init; }
    public decimal Value { get; init; }
    public long Payer { get; init; }
    public long Payee { get; init; }
    public DateTime CreatedAt { get; init; }
}
