using CoreDemoProject.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoreDemoProject.Controllers;

[AllowAnonymous]
public sealed class HomeController : ControllerBase
{
    public IActionResult Index()
    {
        return Ok(Response<object>.Success(new
        {
            Message = "CoreDemoProject is running (Conventional Routing: Home/Index).",
            UtcTime = DateTime.UtcNow
        }));
    }

    public IActionResult Status(string? id)
    {
        return Ok(Response<object>.Success(new
        {
            Controller = "Home",
            Action = "Status",
            OptionalId = id ?? "none"
        }));
    }
}