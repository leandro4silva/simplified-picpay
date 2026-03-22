using Microsoft.EntityFrameworkCore;
using PicPaySimplificado.Api.Services.Notifications;
using PicPaySimplificado.Application.Interfaces;
using PicPaySimplificado.Application.UseCases.Transfer;
using PicPaySimplificado.Application.UseCases.Transfer.ListUserTransfers;
using PicPaySimplificado.Application.UseCases.Users.CreateUser;
using PicPaySimplificado.Infra.Data.EF;
using PicPaySimplificado.Infra.Data.EF.Repositories;
using PicPaySimplificado.Infra.Http;

namespace PicPaySimplificado.Api.Configurations;

public static class DependenciesConfiguration
{
    public static IServiceCollection AddPicPayDependencies(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment
    )
    {
        var externalBaseUrl = configuration["ExternalServices:BaseUrl"];
        if (string.IsNullOrWhiteSpace(externalBaseUrl))
        {
            if (environment.IsEnvironment("Test"))
            {
                externalBaseUrl = "https://util.devi.tools/";
            }
            else
            {
                throw new InvalidOperationException(
                    "Configuração ExternalServices:BaseUrl não encontrada. Defina via User Secrets ou variável de ambiente."
                );
            }
        }

        if (environment.IsEnvironment("Test"))
        {
            services.AddDbContext<PicPaySimplificadoDbContext>(options =>
                options.UseInMemoryDatabase("picpay_test_db"));
        }
        else
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                                   ?? throw new InvalidOperationException("Connection string DefaultConnection não encontrada.");

            services.AddDbContext<PicPaySimplificadoDbContext>(options =>
                options.UseNpgsql(connectionString));
        }

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITransferRepository, TransferRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICreateUser, CreateUser>();
        services.AddScoped<ITransferMoney, TransferMoney>();
        services.AddScoped<IListUserTransfers, ListUserTransfers>();
        services.AddSingleton<InMemoryNotificationDispatcher>();
        services.AddSingleton<INotificationDispatcher>(sp =>
            sp.GetRequiredService<InMemoryNotificationDispatcher>());
        services.AddHostedService<NotificationWorker>();

        services.AddHttpClient<IAuthorizationGateway, AuthorizationGateway>(client =>
        {
            client.BaseAddress = new Uri(externalBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(5);
        });

        services.AddHttpClient<INotificationGateway, NotificationGateway>(client =>
        {
            client.BaseAddress = new Uri(externalBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(5);
        });

        return services;
    }
}
