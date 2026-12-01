using System.Collections.Generic;

namespace Frameset.Core.Query.Dto
{
    public class PageDTO<V>
    {
        public int Page { get; set; }
        public int Limit { get; set; }
        public int Count { get; set; }
        public string OrderField { get; set; } = null!;
        public int Total { get; set; }
        public List<V> Results { get; set; } = new List<V>();

        public PageDTO(int total, int limit)
        {
            Total = total;
            Limit = limit;
            int pageSize = total / limit;
            if (total % limit > 0)
            {
                pageSize++;
            }
            Count = pageSize;
        }
        public PageDTO(int total, int limit, int page)
        {
            Total = total;
            Limit = limit;
            Page = page;
            int pageSize = total / limit;
            if (total % limit > 0)
            {
                pageSize++;
            }
            Count = pageSize;
            if (Page > Count)
            {
                Page = Count;
            }
        }
        public PageDTO(int total, int limit, List<V> list) : this(total, limit)
        {
            Results = list;
        }
        public PageDTO(int total, int limit, int currentPage, List<V> list) : this(total, limit, currentPage)
        {
            Results = list;
        }
    }
}