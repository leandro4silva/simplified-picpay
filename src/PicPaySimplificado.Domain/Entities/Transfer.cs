using PicPaySimplificado.Domain.Exceptions;

namespace PicPaySimplificado.Domain.Entities;

public class Transfer
{
    private Transfer()
    {
    }

    public long Id { get; private set; }
    public decimal Value { get; private set; }
    public long PayerId { get; private set; }
    public long PayeeId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public User Payer { get; private set; } = null!;
    public User Payee { get; private set; } = null!;

    public Transfer(decimal value, long payerId, long payeeId)
    {
        if (value <= 0)
        {
            throw new EntityValidationException("Valor da transferência deve ser maior que zero.");
        }

        if (payerId == payeeId)
        {
            throw new EntityValidationException("Pagador e recebedor devem ser diferentes.");
        }

        Value = decimal.Round(value, 2, MidpointRounding.ToEven);
        PayerId = payerId;
        PayeeId = payeeId;
        CreatedAt = DateTime.UtcNow;
    }
}
