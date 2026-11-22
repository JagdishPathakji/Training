using KnowledgeBaseCore.Services.LifetimeDemo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KnowledgeBaseCore.Controllers
{
    [ApiController]
    [Route("api/di-lifetimes")]
    /*
    [AllowAnonymous] lets us call this learning endpoint without a JWT. 
    */
    [AllowAnonymous]
    public sealed class LifetimeDemoController : ControllerBase
    {
        private readonly SingletonProbe _singletonFromConstructor;
        private readonly ScopedProbe _scopedFromConstructor;
        private readonly TransientProbe _transientFromConstructor;

        public LifetimeDemoController(
            SingletonProbe singletonProbe,
            ScopedProbe scopedProbe,
            TransientProbe transientProbe)
        {
            _singletonFromConstructor = singletonProbe;
            _scopedFromConstructor = scopedProbe;
            _transientFromConstructor = transientProbe;
        }

        [HttpGet]
        public IActionResult Get(
            [FromServices] SingletonProbe singletonFromAction,
            [FromServices] ScopedProbe scopedFromAction,
            [FromServices] TransientProbe transientFromAction)
        {
            return Ok(new
            {
                Singleton = new
                {
                    FromControllerConstructor = _singletonFromConstructor.InstanceId,
                    FromActionParameter = singletonFromAction.InstanceId
                },
                Scoped = new
                {
                    FromControllerConstructor = _scopedFromConstructor.InstanceId,
                    FromActionParameter = scopedFromAction.InstanceId
                },
                Transient = new
                {
                    FromControllerConstructor = _transientFromConstructor.InstanceId,
                    FromActionParameter = transientFromAction.InstanceId
                }
            });
        }
    }
}