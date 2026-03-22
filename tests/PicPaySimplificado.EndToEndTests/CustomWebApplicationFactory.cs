using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PicPaySimplificado.Application.Interfaces;

namespace PicPaySimplificado.EndToEndTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Test");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(IAuthorizationGateway));
            services.AddScoped<IAuthorizationGateway, FakeAuthorizationGateway>();

            services.RemoveAll(typeof(INotificationGateway));
            services.AddScoped<INotificationGateway, FakeNotificationGateway>();
        });
    }

    private sealed class FakeAuthorizationGateway : IAuthorizationGateway
    {
        public Task<bool> IsAuthorizedAsync(CancellationToken cancellationToken)
            => Task.FromResult(true);
    }

    private sealed class FakeNotificationGateway : INotificationGateway
    {
        public Task NotifyAsync(long userId, string message, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }
}
