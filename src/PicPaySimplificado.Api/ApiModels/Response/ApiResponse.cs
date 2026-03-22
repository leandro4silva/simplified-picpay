namespace PicPaySimplificado.Api.ApiModels.Response;

public class ApiResponse<T>
{
    public T Data { get; init; }

    public ApiResponse(T data)
    {
        Data = data;
    }
}
