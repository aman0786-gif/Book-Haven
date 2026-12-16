using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace Ecommerce_Book_Project.DataAccess.Repository.IRepository
{
    public interface IRepository<T> where T : class //interface connect hoga category covertype ke sath or multiple jitne bhi table hei 
    {
        void Add(T entity);//save/add code 
        void Update(T entity);
        T Get(int id);
        IEnumerable<T> GetAll(Expression<Func<T, bool>> filter = null, 
            Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
            string includeProperties = null); //category, covertype/total table aayenge
        T FirstOrDefault(Expression<Func<T, bool>> filter = null, string includeProperties=null);
        void Remove(int  id);
        void Remove(T entity);//same name different parameter
        void RemoveRange(IEnumerable<T> entities);

    }
}
