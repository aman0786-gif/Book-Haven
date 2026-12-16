using System;
using System.Collections.Generic;
using System.Text;

namespace Ecommerce_Book_Project.Utility
{
    public class SD
    {
        //Roles
        public const string Role_Admin = "Admin User";
        public const string Role_Employee = "Employee User";
        public const string Role_Company = "Company User";
        public const string Role_Indivisual = "Indivisual User";

        //Session
        public const string Ss_CartSessionCount = "Cart Count Session";

        //Make fuction GetPriceBasedOnQuantity

        public static double GetPriceBasedOnQuantity(double quantity, double price, double price50, double price100)
        {
            if (quantity < 50)
                return price;
            else if (quantity < 100)
                return price50;
            return price100;
        }

        public static double GetPriceForUser(bool isCompanyUser, double quantity, double price, double price50, double price100)
        {
            if (!isCompanyUser)
                return price;
            return GetPriceBasedOnQuantity(quantity, price, price50, price100);
        }
        //Order Status 
        public const string OrderStatusPending = "Pending";
        public const string OrderStatusApproved = "Approved";
        public const string OrderStatusProcessing = "Processing";
        public const string OrderStatusShipped = "Shipped";
        public const string OrderStatusCancelled = "Cancelled";
        public const string OrderStatusRefunded = "Refunded";

        //Paymnet Status

        public const string PaymentStatusPending = "Pending";
        public const string PaymentStatusApproved = "Approved";
        public const string PaymentStatusDelayPayment = "PaymentStatusDelay";
        public const string PaymentStatusRejected = "Rejected";

        public const string OrderStatusPartiallyCancelled = "Partially Cancelled";
        public const string PaymentStatusPartiallyRefunded = "Partially Refunded";
        public const string PaymentStatusRefunded = "Refunded";
        public const string PaymentStatusCancelled = "Cancelled";

        /// <summary>
        /// Converts legacy Windows-style backslash image paths (e.g. \images\products\a.png)
        /// into web-safe forward-slash URLs (/images/products/a.png).
        /// </summary>
        public static string NormalizeImageUrl(string imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
                return string.Empty;

            var normalized = imageUrl.Replace('\\', '/').Trim();
            if (!normalized.StartsWith("/") &&
                !normalized.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !normalized.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                !normalized.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                normalized = "/" + normalized;
            }
            return normalized;
        }
    }
}
