using Ecommerce_Book_Project.DataAccess.Repository.Repository;
using System;
using System.Collections.Generic;
using System.Text;

namespace Ecommerce_Book_Project.DataAccess.Repository.IRepository
{
    public interface IUnitOfWork
    {
        ICategoryRepository Category { get; }
        ICoverTypeRepository CoverType { get; }
        IProductRepository Product { get; }
        ICompanyRepository Company { get; }
        IApplicationUserRepository ApplicationUser { get; } 
        IShoppingCartRepository ShoppingCart { get; }
        IOrderHeaderRepsitory OrderHeader {  get; }
        IOrderDetailRepository OrderDetail { get; }
        void Save();
    }
}
