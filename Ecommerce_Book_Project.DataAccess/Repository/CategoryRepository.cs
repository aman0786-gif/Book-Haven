using Ecommerce_Book_Project.DataAccess.Data;
using Ecommerce_Book_Project.DataAccess.Repository.IRepository;
using Ecommerce_Book_Project.DataAccess.Repository.Repository;
using Ecommerce_Book_Project.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Ecommerce_Book_Project.DataAccess.Repository
{
    public class CategoryRepository : Repository<Category>, ICategoryRepository
    {
        private readonly ApplicationDbContext _context;
        public CategoryRepository(ApplicationDbContext context) : base(context)
        {
           _context = context;
        }
    }
}
