using Frameset.Core.Annotation;
using Frameset.Core.Exceptions;
using Frameset.Core.Linq;
using Frameset.Core.Model;
using Frameset.Core.Query;
using Frameset.Core.Query.Dto;
using Frameset.Core.Service;
using Frameset.Core.Utils;
using Microsoft.AspNetCore.Mvc;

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
            CheckService();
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
            CheckService();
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
            CheckService();
            return _service.QueryPage<T>(query);
        }
        [NonAction]
        protected PageDTO<T> QueryModelPage<T>(PageQuery query)
        {
            CheckService();
            return _service.QueryPage<T>(query);
        }
        [NonAction]
        protected PageDTO<T> QueryPageLinq<T>(PageQuery query, IQueryable<T> linqQuery) where T : notnull
        {
            CheckService();
            if (linqQuery is CustomQueryable<T> customQuery)
                return _service.QueryPageLinq(query, customQuery);
            throw new NotSupportedException("must be CustomQueryable");
        }
        [NonAction]
        protected JsonResult GetEntity(P id)
        {
            CheckService();
            V vo = _service.GetById(id);
            return OutputMsg(vo);
        }
        [NonAction]
        protected JsonResult RemoveEntity(P id)
        {
            CheckService();
            return OutputMsg(_service.RemoveEntity([id]));
        }
        [NonAction]
        protected JsonResult RemoveEntities(string ids)
        {
            CheckService();
            List<P> idsArr = [];
            string[] idsStrArr = ids.Split(',');
            foreach (var idStr in idsStrArr)
            {
                idsArr.Add((P)Convert.ChangeType(idStr, typeof(P)));
            }
            return OutputMsg(_service.RemoveEntity(idsArr));
        }
        private void CheckService()
        {
            if (_service == null)
            {
                throw new ConfigIncorrectException("service not registered");
            }
        }
    }
}
