namespace PicPaySimplificado.Application.UseCases.Users.CreateUser;

public interface ICreateUser
{
    Task<CreateUserOutput> Handle(
        CreateUserInput request,
        CancellationToken cancellationToken
    );
}
