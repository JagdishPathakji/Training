using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using KnowledgeBaseCore.Data.Models;
using Microsoft.AspNetCore.Authorization;
using KnowledgeBaseCore.Data.Repositories;

namespace KnowledgeBaseCore.Controllers;

/*
A controller marked with [ApiController], ASP.NET Core automatically returns 400 Bad Request when it detects a model-binding or validation error. The action is not called. 
*/
[Authorize]
[ApiController]
[Route("api/users")]
public sealed class UsersController : ControllerBase
{
    private readonly UserRepository _userRepository;

    public UsersController(UserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    [HttpGet("{username}")]
    public IActionResult GetByUsername(string username)
    {
        UserRecord? user = _userRepository.GetByUsername(username);

        if (user is null)
        {
            return NotFound();
        }

        return Ok(new
        {
            user.Username,
            user.Bio,
            user.CreatedAt
        });
    }

    [HttpGet("{username}/roles")]
    public ActionResult<List<RoleRecord>> GetRoles(string username)
    {
        UserRecord? user = _userRepository.GetByUsername(username);

        if (user is null)
        {
            return NotFound();
        }

        List<RoleRecord> roles =
            _userRepository.GetRolesForUser(user.UserId);

        return Ok(roles);
    }
}

/*
A controller action’s return type tells ASP.NET Core what kind of result the action can produce. The framework then turns that result into an HTTP response.

For example:
- Ok(roles) creates an OK result: HTTP 200, with roles as the response body.
- NotFound() creates a not-found result: HTTP 404.

IActionResult
IActionResult is an interface for HTTP action results. An action can return different results—such as Ok(...) and NotFound()—because both implement that interface.

ActionResult<T>
ActionResult<T> is a more specific return type. It says that a successful response has body type T, while still allowing HTTP results such as NotFound().

In RolesController, the successful body is a list of roles, so this is informative:
    public ActionResult<List<RoleRecord>> GetAll()
It tells the reader—and API tooling—that the successful response contains a List<RoleRecord>.

Success returns a known object or list - ActionResult<T>
The action may return different kinds of results - IActionResult.
*/