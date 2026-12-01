using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.Tokens;
using System.Diagnostics;

namespace Frameset.Web.Handler
{
    public class PermissionHandler : AuthorizationHandler<PermissionRequirement>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
        {
            var httpContext = context.Resource as DefaultHttpContext;
            Trace.Assert(httpContext != null, "");
            var resource = httpContext.Request.Path;
            string method = httpContext.Request.Method.ToLower();
            var permissionCodes = context.User.Claims.Where(c => c.Type == "PermissionCodes");
            List<string> permissions = permissionCodes.IsNullOrEmpty() ? [] : new(permissionCodes.First().Value.Split(','));
            bool fit = true;
            bool permit = false;
            if (!string.IsNullOrWhiteSpace(requirement.Url))
            {
                fit = resource.ToString().StartsWith(requirement.Url);
            }
            if (fit)
            {
                if (!requirement.AllowMethods.IsNullOrEmpty())
                {
                    fit = requirement.AllowMethods.Select(x => string.Equals(x, method, StringComparison.OrdinalIgnoreCase)).Any();
                }
                if (fit)
                {
                    if (!string.IsNullOrWhiteSpace(requirement.Roles))
                    {
                        List<string> fitRoles = new(requirement.Roles.Split(','));
                        foreach (string role in fitRoles)
                        {
                            permit = context.User.IsInRole(role);
                            if (permit)
                            {
                                break;
                            }
                        }
                    }
                    if (!permit && !string.IsNullOrWhiteSpace(requirement.Codes) && !permissions.IsNullOrEmpty())
                    {
                        List<string> fitCodes = new(requirement.Codes.Split(','));
                        permit = fitCodes.Select(x => permissions.Contains(x)).Any();
                    }
                }
            }
            if (permit)
            {
                context.Succeed(requirement);
            }
            else
            {
                context.Fail();
            }
            return Task.CompletedTask;
        }
    }
}
