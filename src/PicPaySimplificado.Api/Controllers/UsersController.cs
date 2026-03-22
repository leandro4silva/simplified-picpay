using Microsoft.AspNetCore.Mvc;
using PicPaySimplificado.Api.ApiModels.Response;
using PicPaySimplificado.Application.UseCases.Transfer.ListUserTransfers;
using PicPaySimplificado.Api.ApiModels.Users;
using PicPaySimplificado.Application.UseCases.Users.CreateUser;

namespace PicPaySimplificado.Api.Controllers;

[ApiController]
[Route("users")]
public class UsersController : ControllerBase
{
    private readonly ICreateUser _createUser;
    private readonly IListUserTransfers _listUserTransfers;

    public UsersController(ICreateUser createUser, IListUserTransfers listUserTransfers)
    {
        _createUser = createUser;
        _listUserTransfers = listUserTransfers;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CreateUserOutput>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        [FromBody] CreateUserRequest request,
        CancellationToken cancellationToken
    )
    {
        var input = new CreateUserInput
        {
            FullName = request.FullName,
            Document = request.Document,
            Email = request.Email,
            Password = request.Password,
            UserType = request.UserType,
            InitialBalance = request.InitialBalance
        };

        var output = await _createUser.Handle(input, cancellationToken);
        return CreatedAtAction(nameof(Create), new { output.Id }, new ApiResponse<CreateUserOutput>(output));
    }

    [HttpGet("{id:long}/transfers")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TransferHistoryItemOutput>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTransfers(
        [FromRoute] long id,
        CancellationToken cancellationToken
    )
    {
        var output = await _listUserTransfers.Handle(
            new ListUserTransfersInput { UserId = id },
            cancellationToken
        );
        return Ok(new ApiResponse<IReadOnlyList<TransferHistoryItemOutput>>(output));
    }
}
