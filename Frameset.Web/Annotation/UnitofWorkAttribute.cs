using Frameset.Core.Context;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Frameset.Web.Annotation
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public class UnitofWorkAttribute : Attribute, IAsyncActionFilter
    {
        public string DsName
        {
            get;
        }
        public UnitofWorkAttribute(string dsName = "core")
        {
            DsName = dsName;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var unitOfWork = context.HttpContext.RequestServices.GetRequiredService<IUnitofWork>();
            unitOfWork.SetDsName(DsName);
            unitOfWork.TurnOffAutoCommit();
            unitOfWork.BeginTransaction();
            var executedContext = await next();

            bool isErrorResult = executedContext.Result is IStatusCodeActionResult { StatusCode: >= 400 };

            if (executedContext.Exception == null && !isErrorResult)
            {
                unitOfWork.Commit();
            }
            else
            {
                unitOfWork.Rollback();
            }
            unitOfWork.ResetAutoCommit();

        }
    }
}
