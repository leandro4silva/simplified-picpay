using PicPaySimplificado.Domain.Enums;

namespace PicPaySimplificado.Application.UseCases.Users.CreateUser;

public class CreateUserInput
{
    public string FullName { get; set; } = string.Empty;
    public string Document { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public UserType UserType { get; set; }
    public decimal InitialBalance { get; set; }
}
