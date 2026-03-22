using FluentAssertions;
using PicPaySimplificado.Domain.Entities;
using PicPaySimplificado.Domain.Exceptions;

namespace PicPaySimplificado.UnitTests.Domain;

public class WalletTests
{
    [Fact]
    public void Debit_WhenBalanceIsInsufficient_ShouldThrow()
    {
        var wallet = new Wallet(10m);

        var act = () => wallet.Debit(11m);

        act.Should().Throw<EntityValidationException>()
            .WithMessage("*Saldo insuficiente*");
    }

    [Fact]
    public void CreditAndDebit_ShouldUpdateBalance()
    {
        var wallet = new Wallet(100m);

        wallet.Debit(40m);
        wallet.Credit(10m);

        wallet.Balance.Should().Be(70m);
    }
}
