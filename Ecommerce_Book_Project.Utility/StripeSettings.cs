using System;
using System.Collections.Generic;
using System.Text;

namespace Ecommerce_Book_Project.Utility
{
    public class StripeSettings
    {
        public string PublishableKey { get; set; }
        public string SecretKey { get; set; }
        public string Currency { get; set; } = "inr";
    }
}
