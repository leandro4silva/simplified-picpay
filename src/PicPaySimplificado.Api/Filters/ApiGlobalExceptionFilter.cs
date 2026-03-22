using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using PicPaySimplificado.Api.ApiModels.Response;
using PicPaySimplificado.Application.Exceptions;
using PicPaySimplificado.Domain.Exceptions;

namespace PicPaySimplificado.Api.Filters;

public class ApiGlobalExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var exception = context.Exception;
        int statusCode;
        string mensagem;

        switch (exception)
        {
            case EntityValidationException:
                statusCode = StatusCodes.Status422UnprocessableEntity;
                mensagem = exception.Message;
                break;
            case NotFoundException:
                statusCode = StatusCodes.Status404NotFound;
                mensagem = exception.Message;
                break;
            case ConflictException:
                statusCode = StatusCodes.Status409Conflict;
                mensagem = exception.Message;
                break;
            case BusinessException:
                statusCode = StatusCodes.Status422UnprocessableEntity;
                mensagem = exception.Message;
                break;
            default:
                statusCode = StatusCodes.Status500InternalServerError;
                mensagem = exception.Message;
                break;
        }

        context.HttpContext.Response.StatusCode = statusCode;
        context.Result = new ObjectResult(new ApiErrorResponse(mensagem));
        context.ExceptionHandled = true;
    }
}
