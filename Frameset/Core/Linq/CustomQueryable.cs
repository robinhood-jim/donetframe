using Frameset.Core.Dao;
using Frameset.Core.Exceptions;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

namespace Frameset.Core.Linq
{
    public class CustomQueryable<T> : IQueryable<T>
    {
        public Expression Expression { get; }
        public IQueryProvider Provider { get; }
        public Type ElementType => typeof(T);
        private readonly IAdoDao dao;
        public CustomQueryable(IQueryProvider provider, IAdoDao dao, Expression expression)
        {
            Expression = expression;
            Provider = provider;
            this.dao = dao;
        }
        public CustomQueryable(IAdoDao dao)
        {
            this.dao = dao;
            Provider = new CustomQueryProvider(dao);
            Expression = Expression.Constant(this);
        }

        public IEnumerator<T> GetEnumerator()
        {
            return Provider.Execute<IEnumerable<T>>(Expression).GetEnumerator();
        }
        public TranslationResult Translate()
        {
            if (typeof(CustomQueryProvider).IsInstanceOfType(Provider))
            {
                CustomQueryProvider? provider = Provider as CustomQueryProvider;
                return provider!.Transalte(Expression);
            }
            throw new ConfigIncorrectException("config Provider not CustomQueryProvider,so can not using this Method");
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        public void And(bool condition, Expression expression)
        {
            if (condition)
            {
                Expression.And(Expression, expression);
            }
        }

    }
    public class CustomOrderedQueryable<T> : CustomQueryable<T>, IOrderedQueryable<T>
    {
        public CustomOrderedQueryable(IQueryProvider provider, IAdoDao dao, Expression expression)
            : base(provider, dao, expression)
        {
        }
    }
    public static class CustomQueryableExtension
    {

    }
}
