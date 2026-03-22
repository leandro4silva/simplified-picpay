using PicPaySimplificado.Domain.Exceptions;

namespace PicPaySimplificado.Domain.Entities;

public class Wallet
{
    private Wallet()
    {
    }

    public long Id { get; private set; }
    public long UserId { get; private set; }
    public decimal Balance { get; private set; }
    public User User { get; private set; } = null!;

    public Wallet(decimal initialBalance)
    {
        if (initialBalance < 0)
        {
            throw new EntityValidationException("Saldo inicial não pode ser negativo.");
        }

        Balance = decimal.Round(initialBalance, 2, MidpointRounding.ToEven);
    }

    public void Credit(decimal amount)
    {
        ValidateAmount(amount);
        Balance = decimal.Round(Balance + amount, 2, MidpointRounding.ToEven);
    }

    public void Debit(decimal amount)
    {
        ValidateAmount(amount);
        if (Balance < amount)
        {
            throw new EntityValidationException("Saldo insuficiente.");
        }

        Balance = decimal.Round(Balance - amount, 2, MidpointRounding.ToEven);
    }

    private static void ValidateAmount(decimal amount)
    {
        if (amount <= 0)
        {
            throw new EntityValidationException("Valor da operação deve ser maior que zero.");
        }
    }
}
