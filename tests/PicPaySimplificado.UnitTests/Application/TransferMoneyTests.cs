using FluentAssertions;
using Moq;
using PicPaySimplificado.Application.Interfaces;
using PicPaySimplificado.Application.UseCases.Transfer;
using PicPaySimplificado.Domain.Entities;
using PicPaySimplificado.Domain.Enums;
using PicPaySimplificado.Domain.Exceptions;

namespace PicPaySimplificado.UnitTests.Application;

public class TransferMoneyTests
{
    [Fact]
    public async Task Handle_WhenPayerIsMerchant_ShouldThrow()
    {
        var payer = new User("Lojista", "12345678909", "merchant@picpay.com", "123456", UserType.Merchant);
        var payee = new User("User", "11144477735", "user@picpay.com", "123456", UserType.Common);
        payee.Wallet.Credit(100);

        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(x => x.GetByIdForUpdateAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((long id, CancellationToken _) => id == 1 ? payer : payee);
        userRepo.Setup(x => x.GetByIdAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((long id, CancellationToken _) => id == 1 ? payer : payee);

        var sut = new TransferMoney(
            userRepo.Object,
            Mock.Of<ITransferRepository>(),
            Mock.Of<IAuthorizationGateway>(),
            Mock.Of<INotificationDispatcher>(),
            Mock.Of<IUnitOfWork>()
        );

        var act = () => sut.Handle(new TransferInput { Value = 10, Payer = 1, Payee = 2 }, CancellationToken.None);

        await act.Should().ThrowAsync<EntityValidationException>();
    }

    [Fact]
    public async Task Handle_WhenValid_ShouldTransferAndPersist()
    {
        var payer = new User("Pagador", "11144477735", "payer@picpay.com", "123456", UserType.Common);
        var payee = new User("Recebedor", "12345678909", "payee@picpay.com", "123456", UserType.Merchant);
        payer.Wallet.Credit(100);

        SetEntityId(payer, 1);
        SetEntityId(payee, 2);

        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(x => x.GetByIdForUpdateAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((long id, CancellationToken _) => id == 1 ? payer : payee);
        userRepo.Setup(x => x.GetByIdAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((long id, CancellationToken _) => id == 1 ? payer : payee);

        var transferRepo = new Mock<ITransferRepository>();
        transferRepo.Setup(x => x.InsertAsync(It.IsAny<Transfer>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var authGateway = new Mock<IAuthorizationGateway>();
        authGateway.Setup(x => x.IsAuthorizedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var notificationDispatcher = new Mock<INotificationDispatcher>();
        notificationDispatcher.Setup(x => x.EnqueueAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var uow = new Mock<IUnitOfWork>();
        uow.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var sut = new TransferMoney(
            userRepo.Object,
            transferRepo.Object,
            authGateway.Object,
            notificationDispatcher.Object,
            uow.Object
        );

        var result = await sut.Handle(
            new TransferInput { Value = 50, Payer = 1, Payee = 2 },
            CancellationToken.None
        );

        result.Value.Should().Be(50m);
        payer.Wallet.Balance.Should().Be(50m);
        payee.Wallet.Balance.Should().Be(50m);
        transferRepo.Verify(x => x.InsertAsync(It.IsAny<Transfer>(), It.IsAny<CancellationToken>()), Times.Once);
        notificationDispatcher.Verify(x => x.EnqueueAsync(2, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenInsufficientBalance_ShouldThrowAndRollback()
    {
        var payer = new User("Pagador", "11144477735", "payer2@picpay.com", "123456", UserType.Common);
        var payee = new User("Recebedor", "12345678909", "payee2@picpay.com", "123456", UserType.Merchant);
        payer.Wallet.Credit(20);

        SetEntityId(payer, 1);
        SetEntityId(payee, 2);

        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(x => x.GetByIdForUpdateAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((long id, CancellationToken _) => id == 1 ? payer : payee);
        userRepo.Setup(x => x.GetByIdAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((long id, CancellationToken _) => id == 1 ? payer : payee);

        var authGateway = new Mock<IAuthorizationGateway>();
        authGateway.Setup(x => x.IsAuthorizedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var uow = new Mock<IUnitOfWork>();
        uow.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var sut = new TransferMoney(
            userRepo.Object,
            Mock.Of<ITransferRepository>(),
            authGateway.Object,
            Mock.Of<INotificationDispatcher>(),
            uow.Object
        );

        var act = () => sut.Handle(
            new TransferInput { Value = 50, Payer = 1, Payee = 2 },
            CancellationToken.None
        );

        await act.Should().ThrowAsync<EntityValidationException>()
            .WithMessage("*Saldo insuficiente*");
        uow.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private static void SetEntityId(object entity, long id)
    {
        var property = entity.GetType().GetProperty("Id");
        property!.SetValue(entity, id);
    }
}
