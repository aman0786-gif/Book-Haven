using System.Collections.Generic;

namespace Ecommerce_Book_Project.Models.ViewModels
{
    public class OrderConfirmationVM
    {
        public int OrderId { get; set; }
        public OrderHeader OrderHeader { get; set; }
        public IEnumerable<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }
}
