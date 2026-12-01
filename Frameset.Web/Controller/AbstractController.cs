using Frameset.Core.Annotation;
using Frameset.Core.Linq;
using Frameset.Core.Model;
using Frameset.Core.Query;
using Frameset.Core.Query.Dto;
using Frameset.Core.Service;
using Frameset.Core.Utils;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace Frameset.Web.Controller
{
    public class AbstractController<R, V, P> : AbstractControllerBase where R : IService<V, P> where V : BaseEntity where P : notnull
    {
        [AutoInject]
        protected R _service = default!;

        protected AbstractController(R baseService)
        {
            _service = baseService;
        }
        public AbstractController()
        {

        }
        [NonAction]
        protected JsonResult SaveEntity(object input)
        {
            Trace.Assert(input != null && _service != null);
            bool saveOk = false;
            if (input.GetType() == typeof(V))
            {
                saveOk = _service.SaveEntity((V)input);
            }
            else
            {
                V wrapObj = Activator.CreateInstance<V>();
                BeanUtils.CopyProperties(input, wrapObj);
                saveOk = _service.SaveEntity(wrapObj);
            }
            return OutputMsg(saveOk);
        }
        [NonAction]
        protected JsonResult UpdateEntity(object input)
        {
            Trace.Assert(input != null && _service != null);
            bool saveOk = false;
            if (input.GetType() == typeof(V))
            {
                saveOk = _service.UpdateEntity((V)input);
            }
            else
            {
                V entity = Activator.CreateInstance<V>();
                BeanUtils.CopyProperties(input, entity);
                saveOk = _service.UpdateEntity(entity);
            }
            return OutputMsg(saveOk);
        }
        [NonAction]
        protected PageDTO<T> QueryPage<T>(PageQuery query)
        {
            Trace.Assert(_service != null);
            return _service.QueryPage<T>(query);
        }
        [NonAction]
        protected PageDTO<T> QueryModelPage<T>(PageQuery query)
        {
            Trace.Assert(_service != null);
            return _service.QueryPage<T>(query);
        }
        [NonAction]
        protected PageDTO<T> QueryPageLinq<T>(PageQuery query, CustomQueryable<T>? linqQuery) where T : notnull
        {
            return _service.QueryPageLinq(query, linqQuery);
        }
        [NonAction]
        protected JsonResult GetEntity(P id)
        {
            Trace.Assert(_service != null);
            V vo = _service.GetById(id);
            return OutputMsg(vo);
        }
        [NonAction]
        protected JsonResult RemoveEntity(P id)
        {
            Trace.Assert(_service != null);
            return OutputMsg(_service.RemoveEntity([id]));
        }
        [NonAction]
        protected JsonResult RemoveEntities(string ids)
        {
            List<P> idsArr = [];
            string[] idsStrArr = ids.Split(',');
            foreach (var idStr in idsStrArr)
            {
                idsArr.Add((P)Convert.ChangeType(idStr, typeof(P)));
            }
            return OutputMsg(_service.RemoveEntity(idsArr));
        }
    }
}
