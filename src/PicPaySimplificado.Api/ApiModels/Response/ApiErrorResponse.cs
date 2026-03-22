namespace PicPaySimplificado.Api.ApiModels.Response;

/// <summary>
/// Envelope único para respostas de erro da API (JSON: { "mensagem": "..." }).
/// </summary>
public class ApiErrorResponse
{
    public string Mensagem { get; init; }

    public ApiErrorResponse(string mensagem)
    {
        Mensagem = mensagem;
    }
}
