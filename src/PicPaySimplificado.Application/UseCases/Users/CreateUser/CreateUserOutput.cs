namespace PicPaySimplificado.Application.UseCases.Users.CreateUser;

public class CreateUserOutput
{
    public long Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Document { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public decimal Balance { get; init; }
}
