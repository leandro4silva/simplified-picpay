using System.Text.RegularExpressions;

namespace PicPaySimplificado.Domain.Validators;

public static class DocumentValidator
{
    public static bool IsValidCpfOrCnpj(string document)
    {
        var normalized = OnlyDigits(document);
        return IsValidCpf(normalized) || IsValidCnpj(normalized);
    }

    private static string OnlyDigits(string value)
        => Regex.Replace(value, "[^0-9]", string.Empty);

    private static bool IsValidCpf(string cpf)
    {
        if (cpf.Length != 11 || cpf.Distinct().Count() == 1)
        {
            return false;
        }

        var firstDigit = CalculateCpfDigit(cpf, 9);
        var secondDigit = CalculateCpfDigit(cpf, 10);
        return cpf[9] - '0' == firstDigit && cpf[10] - '0' == secondDigit;
    }

    private static int CalculateCpfDigit(string cpf, int length)
    {
        var sum = 0;
        var weight = length + 1;
        for (var i = 0; i < length; i++)
        {
            sum += (cpf[i] - '0') * weight--;
        }

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }

    private static bool IsValidCnpj(string cnpj)
    {
        if (cnpj.Length != 14 || cnpj.Distinct().Count() == 1)
        {
            return false;
        }

        var firstDigit = CalculateCnpjDigit(cnpj, 12);
        var secondDigit = CalculateCnpjDigit(cnpj, 13);
        return cnpj[12] - '0' == firstDigit && cnpj[13] - '0' == secondDigit;
    }

    private static int CalculateCnpjDigit(string cnpj, int length)
    {
        var firstWeights = new[] { 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
        var secondWeights = new[] { 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
        var weights = length == 12 ? firstWeights : secondWeights;

        var sum = 0;
        for (var i = 0; i < length; i++)
        {
            sum += (cnpj[i] - '0') * weights[i];
        }

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
