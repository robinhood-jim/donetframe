using Frameset.Core.Common;
using Frameset.Core.Linq;
using Frameset.Core.Utils;
using Frameset.Web.Annotation;
using Frameset.Web.Controller;
using Frameset.Web.Model.Org;
using Frameset.Web.Model.User;
using Frameset.WebMvc.Common;
using Frameset.WebMvc.Dto;
using Frameset.WebMvc.QueryDto;
using Frameset.WebMvc.Services.User;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Frameset.WebMvc.Controllers.User
{
    [ApiController]
    [Route("system/employee/")]
    public class EmployeeController : AbstractController<IEmployeeService, Employee, long>
    {
        [HttpGet("{id}")]
        public IActionResult Get(long id)
        {
            return GetEntity(id);
        }
        [HttpPost("save")]
        public IActionResult Save([FromBody] Dictionary<string, object> dict)
        {
            return SaveEntity(dict);
        }
        [HttpPut("update")]
        public IActionResult Update([FromBody] Dictionary<string, object> dict)
        {
            return UpdateEntity(dict);
        }
        [HttpGet("list")]
        public IActionResult list([FromQuery] EmployeeQueryDto query)
        {
            CustomQueryable<Employee> linqQuery = _service.Query();
            IQueryable<Employee> query1 = linqQuery.Where(t => t.Status.Equals(Constants.VALID));

            var page = QueryPageLinq(query, query1 as CustomQueryable<Employee>);
            return OutputMsg(new WebPageDto<Employee>(page.Total, query.PageSize, page.Page, page.Results));
        }
        
        [AllowAnonymous]
        [HttpGet("checkPhone/{phoneNum}")]
        [RepeatSubmit(AllowAccessNum = 3)]
        public IActionResult CheckPhoneNum(string phoneNum)
        {
            IQueryable<Employee> query = _service.Query();
            Dictionary<string, object> dict = [];

            if (_service.GetContext().Count<Employee>(e => e.ContactPhone.Equals(phoneNum) && e.Status.Equals(Constants.VALID)) > 0)
            {
                dict.TryAdd("exists", true);
            }
            else
            {
                dict.TryAdd("exists", false);
            }
            return OutputMsg(dict);
        }

    }
}
