using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ScoutApp.Api.Domain;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Services;

namespace ScoutApp.Api.Controllers;

///<summary>zarządzanie kontami użytkowników</summary>
[ApiController]
[Route("api/users")]
[Authorize(Roles = Roles.Admin)]
public class UsersController(IUserService users) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<UserDto>> List(CancellationToken ct) => users.ListAsync(ct);

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(CreateUserDto dto, CancellationToken ct)
    {
        var user = await users.CreateAsync(dto, ct);
        return StatusCode(StatusCodes.Status201Created, user);
    }

    [HttpPut("{id:int}/password")]
    public async Task<IActionResult> SetPassword(int id, SetPasswordDto dto, CancellationToken ct)
    {
        await users.SetPasswordAsync(id, dto, ct);
        return NoContent();
    }

    ///<summary>blokada konta; skaut nie zaloguje się, a jego aktualny token przestaje działać</summary>
    [HttpPost("{id:int}/block")]
    public async Task<IActionResult> Block(int id, CancellationToken ct)
    {
        await users.SetBlockedAsync(id, true, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/unblock")]
    public async Task<IActionResult> Unblock(int id, CancellationToken ct)
    {
        await users.SetBlockedAsync(id, false, ct);
        return NoContent();
    }
}