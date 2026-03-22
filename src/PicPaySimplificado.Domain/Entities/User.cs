using PicPaySimplificado.Domain.Enums;
using PicPaySimplificado.Domain.Exceptions;
using PicPaySimplificado.Domain.Validators;

namespace PicPaySimplificado.Domain.Entities;

public class User
{
    private User()
    {
    }

    public long Id { get; private set; }
    public string FullName { get; private set; } = null!;
    public string Document { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string Password { get; private set; } = null!;
    public UserType UserType { get; private set; }
    public Wallet Wallet { get; private set; } = null!;

    public User(
        string fullName,
        string document,
        string email,
        string password,
        UserType userType
    )
    {
        Validate(fullName, document, email, password);
        FullName = fullName.Trim();
        Document = NormalizeDocument(document);
        Email = email.Trim().ToLowerInvariant();
        Password = password;
        UserType = userType;
        Wallet = new Wallet(0m);
    }

    public bool CanSendMoney()
        => UserType == UserType.Common;

    private static void Validate(
        string fullName,
        string document,
        string email,
        string password
    )
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new EntityValidationException("Nome completo é obrigatório.");
        }

        if (!DocumentValidator.IsValidCpfOrCnpj(document))
        {
            throw new EntityValidationException("CPF/CNPJ inválido.");
        }

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            throw new EntityValidationException("E-mail inválido.");
        }

        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
        {
            throw new EntityValidationException("Senha deve ter ao menos 6 caracteres.");
        }
    }

    private static string NormalizeDocument(string document)
        => new string(document.Where(char.IsDigit).ToArray());
}
