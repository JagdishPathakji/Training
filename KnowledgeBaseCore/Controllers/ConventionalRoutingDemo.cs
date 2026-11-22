using Microsoft.AspNetCore.Mvc;

namespace KnowledgeBaseCore.Controllers
{
    public class ConventionalRoutingDemo : ControllerBase
    {
        [HttpGet]
        public IActionResult Index()
        {
            return Ok("This endpoint uses conventional routing.");
        }
    }
}
