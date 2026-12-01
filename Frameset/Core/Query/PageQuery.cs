using System.Collections.Generic;

namespace Frameset.Core.Query
{
    public class PageQuery
    {
        public int PageSize { get; set; } = 10;
        public int CurrentPage { get; set; } = 1;
        public string QueryId { get; set; } = string.Empty;
        public string NameSpace { get; set; } = string.Empty;
        public int PageCount { get; set; } = 0;
        public string OrderField { get; set; } = string.Empty;
        public bool OrderAsc { get; set; } = false;
        public string Order { get; set; } = string.Empty;
        public int Total { get; set; }
        public string QuerySql { get; set; } = string.Empty;
        public Dictionary<string, object> Parameters { get; set; } = new Dictionary<string, object>();
        public Dictionary<string, string> MappingColumns { get; set; } = new Dictionary<string, string>();
        public PageQuery()
        {

        }
        public PageQuery(int pageSize)
        {
            PageSize = pageSize;
        }
        public PageQuery(int pageSize, int currentPage) : this(pageSize)
        {
            CurrentPage = currentPage;
        }
        public PageQuery(int pageSize, int currentPage, int total) : this(pageSize, currentPage)
        {
            Total = total;
        }
    }
}