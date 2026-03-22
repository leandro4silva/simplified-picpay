using Microsoft.AspNetCore.Mvc;
using PicPaySimplificado.Api.ApiModels.Response;
using PicPaySimplificado.Api.ApiModels.Transfer;
using PicPaySimplificado.Application.UseCases.Transfer;

namespace PicPaySimplificado.Api.Controllers;

[ApiController]
[Route("transfer")]
public class TransferController : ControllerBase
{
    private readonly ITransferMoney _transferMoney;

    public TransferController(ITransferMoney transferMoney)
    {
        _transferMoney = transferMoney;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<TransferOutput>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Transfer(
        [FromBody] TransferRequest request,
        CancellationToken cancellationToken
    )
    {
        var input = new TransferInput
        {
            Value = request.Value,
            Payer = request.Payer,
            Payee = request.Payee
        };
        var output = await _transferMoney.Handle(input, cancellationToken);
        return Ok(new ApiResponse<TransferOutput>(output));
    }
}
