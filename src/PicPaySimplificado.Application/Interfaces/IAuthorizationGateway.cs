namespace PicPaySimplificado.Application.Interfaces;

public interface IAuthorizationGateway
{
    Task<bool> IsAuthorizedAsync(CancellationToken cancellationToken);
}
