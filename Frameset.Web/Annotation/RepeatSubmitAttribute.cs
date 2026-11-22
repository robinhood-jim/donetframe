using Frameset.Core.Context;
using Frameset.Web.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;


namespace Frameset.Web.Annotation
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class RepeatSubmitAttribute : Attribute, IActionFilter
    {
        private readonly RepeatedSubmitCache _cache;
        public RepeatSubmitAttribute()
        {
            _cache = RegServiceContext.GetBean<RepeatedSubmitCache>();
        }
        public bool BannIp
        {
            get; set;
        } = false;
        public long AllowInterval
        {
            get; set;
        } = 5000;
        public int AllowAccessNum
        {
            get; set;
        } = 0;


        public void OnActionExecuted(ActionExecutedContext context)
        {

        }

        public void OnActionExecuting(ActionExecutingContext context)
        {
            (bool passed, string message) = _cache.DoRequestPermitAsync(context.HttpContext.Request, this).GetAwaiter().GetResult();
            if (!passed)
            {
                var jsonPayload = new
                {
                    Status = 500,
                    Error = "NotAllowed",
                    Message = message
                };
                context.Result = new JsonResult(jsonPayload)
                {

                };
            }

        }
    }
}
