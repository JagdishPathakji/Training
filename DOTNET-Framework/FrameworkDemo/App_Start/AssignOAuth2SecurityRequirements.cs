using Swashbuckle.Swagger;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Http;
using System.Web.Http.Description;

namespace FrameworkDemo.App_Start
{
    public class AssignOAuth2SecurityRequirements : IOperationFilter
    {
        public void Apply(Operation operation, SchemaRegistry schemaRegistry, ApiDescription apiDescription)
        {
            // check if the action method or controller has [Authorize]
            var authorizeAttributes = apiDescription.GetControllerAndActionAttributes<AuthorizeAttribute>();

            if(authorizeAttributes.Any())
            {
                if(operation.security == null)
                {
                    operation.security = new List<IDictionary<string, IEnumerable<string>>>();
                }

                var oAuthRequirements = new Dictionary<string, IEnumerable<string>>
                {
                    { "api_key", new string[] { } }
                };

                // Adds the padlock lock icon 🔒 to this endpoint
                operation.security.Add(oAuthRequirements);
            }
        }
    }
}
