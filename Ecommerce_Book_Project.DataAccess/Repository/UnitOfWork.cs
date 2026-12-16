using Ecommerce_Book_Project.DataAccess.Data;
using Ecommerce_Book_Project.DataAccess.Repository.IRepository;
using Ecommerce_Book_Project.DataAccess.Repository.Repository;
using Ecommerce_Book_Project.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Ecommerce_Book_Project.DataAccess.Repository
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;
        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
            Category = new CategoryRepository(context);//iski jagah _context bhi use kar sakte hein 
            CoverType = new CoverTypeRepository(context);//iski jagah _context bhi use kar sakte hein
            Product = new ProductRepository(context);//iski jagah _context bhi use kar sakte hein 
            Company = new CompanyRepository(context);
            ApplicationUser = new ApplicationUserRepository(context);
            ShoppingCart = new ShoppingCartRepository(context);
            OrderHeader = new OrderHeaderRepsitory(context);
            OrderDetail = new OrderDetailRepository(context);
        }
        public ICategoryRepository Category { private set; get;  }
        public ICoverTypeRepository CoverType { private set; get;  }
        public IProductRepository Product { private set; get; }
        public ICompanyRepository Company { private set; get; }
        public IApplicationUserRepository ApplicationUser { private set; get; }
        public IShoppingCartRepository ShoppingCart { private set; get; }
        public IOrderHeaderRepsitory OrderHeader {  private set; get; }
        public IOrderDetailRepository OrderDetail { private set; get; }

        public void Save()
        {
            _context.SaveChanges();
        }
    }
}
