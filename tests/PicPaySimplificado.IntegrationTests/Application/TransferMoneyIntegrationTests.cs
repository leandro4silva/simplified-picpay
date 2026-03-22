using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using PicPaySimplificado.Application.Interfaces;
using PicPaySimplificado.Application.UseCases.Transfer;
using PicPaySimplificado.Domain.Entities;
using PicPaySimplificado.Domain.Enums;
using PicPaySimplificado.Domain.Exceptions;
using PicPaySimplificado.Infra.Data.EF;
using PicPaySimplificado.Infra.Data.EF.Repositories;

namespace PicPaySimplificado.IntegrationTests.Application;

public class TransferMoneyIntegrationTests
{
    [Fact]
    public async Task Handle_ShouldPersistTransferAndUpdateBalances()
    {
        var dbOptions = new DbContextOptionsBuilder<PicPaySimplificadoDbContext>()
            .UseInMemoryDatabase(databaseName: $"db-{Guid.NewGuid()}")
            .Options;

        await using var dbContext = new PicPaySimplificadoDbContext(dbOptions);
        var payer = new User("Pagador", "11144477735", "payer@local.com", "123456", UserType.Common);
        var payee = new User("Lojista", "12345678909", "payee@local.com", "123456", UserType.Merchant);
        payer.Wallet.Credit(120m);

        await dbContext.Users.AddRangeAsync(payer, payee);
        await dbContext.SaveChangesAsync();

        IUserRepository userRepository = new UserRepository(dbContext);
        ITransferRepository transferRepository = new TransferRepository(dbContext);
        IUnitOfWork unitOfWork = new UnitOfWork(dbContext);
        IAuthorizationGateway authorizationGateway = new FakeAuthorizationGateway(true);
        INotificationDispatcher notificationDispatcher = new FakeNotificationDispatcher();

        var sut = new TransferMoney(
            userRepository,
            transferRepository,
            authorizationGateway,
            notificationDispatcher,
            unitOfWork
        );

        var output = await sut.Handle(
            new TransferInput { Value = 20m, Payer = payer.Id, Payee = payee.Id },
            CancellationToken.None
        );

        output.TransferId.Should().BeGreaterThan(0);
        dbContext.Wallets.Single(x => x.UserId == payer.Id).Balance.Should().Be(100m);
        dbContext.Wallets.Single(x => x.UserId == payee.Id).Balance.Should().Be(20m);
        dbContext.Transfers.Should().ContainSingle(x => x.Id == output.TransferId);
    }

    [Fact]
    public async Task Handle_WithConcurrentTransfersFromSamePayer_ShouldAllowOnlyOne()
    {
        var dbName = $"db-{Guid.NewGuid()}";
        var options = new DbContextOptionsBuilder<PicPaySimplificadoDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        await using (var seedContext = new PicPaySimplificadoDbContext(options))
        {
            var payer = new User("Pagador", "11144477735", "payer-concurrent@local.com", "123456", UserType.Common);
            var payee = new User("Lojista", "12345678909", "payee-concurrent@local.com", "123456", UserType.Merchant);
            payer.Wallet.Credit(100m);

            await seedContext.Users.AddRangeAsync(payer, payee);
            await seedContext.SaveChangesAsync();
        }

        async Task<bool> TryTransferAsync()
        {
            await using var context = new PicPaySimplificadoDbContext(options);
            var sut = new TransferMoney(
                new UserRepository(context),
                new TransferRepository(context),
                new FakeAuthorizationGateway(true),
                new FakeNotificationDispatcher(),
                new UnitOfWork(context)
            );

            try
            {
                var payerId = context.Users.Single(x => x.Email == "payer-concurrent@local.com").Id;
                var payeeId = context.Users.Single(x => x.Email == "payee-concurrent@local.com").Id;
                await sut.Handle(
                    new TransferInput { Value = 80m, Payer = payerId, Payee = payeeId },
                    CancellationToken.None
                );
                return true;
            }
            catch (EntityValidationException)
            {
                return false;
            }
        }

        var results = await Task.WhenAll(TryTransferAsync(), TryTransferAsync());

        results.Count(x => x).Should().Be(1);
        await using var assertContext = new PicPaySimplificadoDbContext(options);
        var payerIdFinal = assertContext.Users.Single(x => x.Email == "payer-concurrent@local.com").Id;
        var payeeIdFinal = assertContext.Users.Single(x => x.Email == "payee-concurrent@local.com").Id;
        var payerFinal = assertContext.Wallets.Single(x => x.UserId == payerIdFinal);
        var payeeFinal = assertContext.Wallets.Single(x => x.UserId == payeeIdFinal);

        payerFinal.Balance.Should().Be(20m);
        payeeFinal.Balance.Should().Be(80m);
        assertContext.Transfers.Count().Should().Be(1);
    }

    private sealed class FakeAuthorizationGateway : IAuthorizationGateway
    {
        private readonly bool _isAuthorized;

        public FakeAuthorizationGateway(bool isAuthorized)
        {
            _isAuthorized = isAuthorized;
        }

        public Task<bool> IsAuthorizedAsync(CancellationToken cancellationToken)
            => Task.FromResult(_isAuthorized);
    }

    private sealed class FakeNotificationDispatcher : INotificationDispatcher
    {
        public Task EnqueueAsync(long userId, string message, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }
}
