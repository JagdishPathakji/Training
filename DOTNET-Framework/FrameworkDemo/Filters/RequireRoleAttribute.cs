using FrameworkDemo.Helpers;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using System.Web.Http.Controllers;

namespace FrameworkDemo.Filters
{
    public class RequireRoleAttribute : AuthorizeAttribute
    {
        protected override bool IsAuthorized(
            HttpActionContext actionContext)
        {
            return base.IsAuthorized(actionContext);
        }

        protected override void HandleUnauthorizedRequest(
            HttpActionContext actionContext)
        {
            var user = actionContext.RequestContext.Principal;

            bool authenticated =
                user?.Identity?.IsAuthenticated == true;

            HttpStatusCode status = authenticated
                ? HttpStatusCode.Forbidden
                : HttpStatusCode.Unauthorized;

            string message = authenticated
                ? "You do not have the required permission."
                : "Authentication is required.";

            actionContext.Response =
                actionContext.Request.CreateResponse(
                    status,
                    Response<object>.Error(message, status));
        }
    }
}