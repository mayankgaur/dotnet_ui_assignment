using DocQueue.Api.Models;
using DocQueue.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DocQueue.Api.Controllers;

[ApiController]
[Route("api/users")]
public sealed class UsersController : ControllerBase
{
    private readonly UserStore _store;

    public UsersController(UserStore store)
    {
        _store = store;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<UserDto>> GetAll() => Ok(_store.GetAll());

    [HttpGet("{userId}")]
    public ActionResult<UserDto> GetById(string userId)
    {
        var user = _store.GetById(userId);
        return user is null ? NotFound() : Ok(user);
    }

    [HttpPost]
    public ActionResult<UserDto> Create([FromBody] CreateUserRequest request)
    {
        var (user, error) = _store.Create(request);
        if (error is not null)
        {
            return error.Contains("already exists", StringComparison.OrdinalIgnoreCase)
                ? Conflict(error)
                : BadRequest(error);
        }

        return CreatedAtAction(nameof(GetById), new { userId = user!.UserId }, user);
    }

    [HttpPut("{userId}")]
    public ActionResult<UserDto> Update(string userId, [FromBody] UpdateUserRequest request)
    {
        var (user, error) = _store.Update(userId, request);
        if (error is not null) return BadRequest(error);
        return user is null ? NotFound() : Ok(user);
    }

    [HttpDelete("{userId}")]
    public IActionResult Delete(string userId) =>
        _store.Delete(userId) ? NoContent() : NotFound();
}
