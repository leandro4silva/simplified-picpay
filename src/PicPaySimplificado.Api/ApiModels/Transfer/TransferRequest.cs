namespace PicPaySimplificado.Api.ApiModels.Transfer;

public class TransferRequest
{
    public decimal Value { get; set; }
    public long Payer { get; set; }
    public long Payee { get; set; }
}
