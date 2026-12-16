using System;
using System.Collections.Generic;
using System.Text;

namespace Ecommerce_Book_Project.Models.ViewModels
{
    public class ShoppingCartVM
    {
        public IEnumerable<ShoppingCart> ListCart { get; set; }
        public OrderHeader OrderHeader { get; set; }
        public List<int> SelectedCartIds { get; set; } = new List<int>();
    }
}
