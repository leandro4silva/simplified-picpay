namespace PicPaySimplificado.Application.UseCases.Transfer;

public class TransferInput
{
    public decimal Value { get; set; }
    public long Payer { get; set; }
    public long Payee { get; set; }
}
