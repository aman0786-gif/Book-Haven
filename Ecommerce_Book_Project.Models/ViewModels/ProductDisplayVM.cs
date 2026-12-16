using System;
using System.Collections.Generic;
using System.Text;

namespace Ecommerce_Book_Project.Models.ViewModels
{
    public class ProductDisplayVM
    {
        public IEnumerable<Product> Product {  get; set; }
        public IEnumerable<OrderDetail> OrderDetails {  get; set; }
    }
}
