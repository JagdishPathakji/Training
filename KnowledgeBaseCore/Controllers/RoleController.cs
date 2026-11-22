using KnowledgeBaseCore.Data.Models;
using KnowledgeBaseCore.Data.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;

namespace KnowledgeBaseCore.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/roles")]
    public sealed class RolesController : ControllerBase
    {
        private readonly RoleRepository _roleRepository;

        /*
        The constructor asks for RoleRepository. ASP.NET Core supplies it using the registration we added, and supplies the OrmLite factory when it constructs the repository. 
        */
        public RolesController(RoleRepository roleRepository)
        {
            _roleRepository = roleRepository;
        }

        [HttpGet]
        public ActionResult<List<RoleRecord>> GetAll()
        {
            List<RoleRecord> roles = _roleRepository.GetAll();
            return Ok(roles);
        }
    }
}