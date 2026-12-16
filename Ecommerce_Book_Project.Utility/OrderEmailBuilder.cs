using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;

namespace Ecommerce_Book_Project.Utility
{
    public class OrderEmailLineItem
    {
        public string Title { get; set; }
        public string Author { get; set; }
        public int Quantity { get; set; }
        public double UnitPrice { get; set; }
    }

    public class OrderEmailData
    {
        public int OrderId { get; set; }
        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }
        public DateTime OrderDate { get; set; }
        public double OrderTotal { get; set; }
        public string OrderStatus { get; set; }
        public string PaymentStatus { get; set; }
        public string TransactionId { get; set; }
        public string DeliveryAddress { get; set; }
        public string PhoneNumber { get; set; }
        public IEnumerable<OrderEmailLineItem> Items { get; set; } = Enumerable.Empty<OrderEmailLineItem>();
    }

    public static class OrderEmailBuilder
    {
        public static string BuildOrderConfirmationHtml(OrderEmailData data)
        {
            string Enc(string value) => WebUtility.HtmlEncode(value ?? string.Empty);

            var rows = new StringBuilder();
            foreach (var item in data.Items ?? Enumerable.Empty<OrderEmailLineItem>())
            {
                double lineTotal = item.Quantity * item.UnitPrice;
                rows.Append($@"
                    <tr>
                        <td style='padding:10px 12px; border-bottom:1px solid #efe9fa; color:#28124d; font-size:14px;'>
                            <strong>{Enc(item.Title)}</strong>
                            {(string.IsNullOrWhiteSpace(item.Author) ? "" : $"<br/><span style='color:#6b5f80; font-size:12px;'>by {Enc(item.Author)}</span>")}
                        </td>
                        <td style='padding:10px 12px; border-bottom:1px solid #efe9fa; text-align:center; color:#28124d; font-size:14px;'>{item.Quantity}</td>
                        <td style='padding:10px 12px; border-bottom:1px solid #efe9fa; text-align:right; color:#28124d; font-size:14px;'>&#8377;{item.UnitPrice:N2}</td>
                        <td style='padding:10px 12px; border-bottom:1px solid #efe9fa; text-align:right; color:#4a1d8c; font-weight:bold; font-size:14px;'>&#8377;{lineTotal:N2}</td>
                    </tr>");
            }

            string itemsSection = rows.Length > 0
                ? $@"
                    <table style='width:100%; border-collapse:collapse; margin-top:16px; border:1px solid #e7dff4;'>
                        <thead>
                            <tr style='background:#f3eefb; color:#4a1d8c; font-size:12px; text-transform:uppercase;'>
                                <th style='padding:10px 12px; text-align:left;'>Book</th>
                                <th style='padding:10px 12px; text-align:center;'>Qty</th>
                                <th style='padding:10px 12px; text-align:right;'>Unit Price</th>
                                <th style='padding:10px 12px; text-align:right;'>Total</th>
                            </tr>
                        </thead>
                        <tbody>
                            {rows}
                        </tbody>
                    </table>"
                : string.Empty;

            string txnRow = string.IsNullOrWhiteSpace(data.TransactionId)
                ? string.Empty
                : $"<p style='margin:4px 0;'><b>Transaction ID:</b> {Enc(data.TransactionId)}</p>";

            string addressBlock = string.IsNullOrWhiteSpace(data.DeliveryAddress)
                ? string.Empty
                : $@"
                    <div style='background:#fbf9fe; border:1px solid #e7dff4; border-radius:10px; padding:14px 16px; margin-top:16px;'>
                        <p style='margin:0 0 6px 0; color:#4a1d8c; font-weight:bold; font-size:14px;'>Delivery Details</p>
                        <p style='margin:3px 0; font-size:13px; color:#28124d;'><b>Recipient:</b> {Enc(data.CustomerName)}</p>
                        {(string.IsNullOrWhiteSpace(data.PhoneNumber) ? "" : $"<p style='margin:3px 0; font-size:13px; color:#28124d;'><b>Phone:</b> {Enc(data.PhoneNumber)}</p>")}
                        <p style='margin:3px 0; font-size:13px; color:#28124d;'><b>Address:</b> {Enc(data.DeliveryAddress)}</p>
                    </div>";

            return $@"
                <div style='font-family:Segoe UI,Arial,sans-serif; background:#f8f6fc; padding:24px 12px;'>
                    <div style='max-width:640px; margin:0 auto; background:#ffffff; border:1px solid #e7dff4; border-radius:16px; overflow:hidden;'>
                        <div style='background:linear-gradient(135deg,#240d47,#4a1d8c,#7338c9); padding:26px 24px; text-align:center; color:#ffffff;'>
                            <div style='font-size:11px; letter-spacing:2px; text-transform:uppercase; color:#e9d8fd; margin-bottom:6px;'>Book Haven · Official Receipt</div>
                            <h2 style='margin:0; font-size:24px;'>Order Confirmed!</h2>
                            <p style='margin:6px 0 0 0; font-size:13px; color:#f3e8ff;'>Order #{data.OrderId} · {data.OrderDate:dd MMM yyyy, hh:mm tt}</p>
                        </div>

                        <div style='padding:24px; color:#28124d;'>
                            <p style='margin-top:0; font-size:15px;'>Dear <strong>{Enc(string.IsNullOrWhiteSpace(data.CustomerName) ? "Customer" : data.CustomerName)}</strong>,</p>
                            <p style='font-size:14px; color:#55486b; line-height:1.6;'>
                                Thank you for ordering with <strong>Book Haven</strong>. Your order has been received and confirmed for your account ({Enc(data.CustomerEmail)}).
                            </p>

                            <div style='background:#f3eefb; border-radius:10px; padding:14px 16px; font-size:13px;'>
                                <p style='margin:4px 0;'><b>Order ID:</b> #{data.OrderId}</p>
                                <p style='margin:4px 0;'><b>Order Status:</b> {Enc(data.OrderStatus)}</p>
                                <p style='margin:4px 0;'><b>Payment Status:</b> {Enc(data.PaymentStatus)}</p>
                                {txnRow}
                                <p style='margin:6px 0 0 0; font-size:16px; color:#4a1d8c;'><b>Total Amount: &#8377;{data.OrderTotal:N2}</b></p>
                            </div>

                            {itemsSection}
                            {addressBlock}

                            <p style='margin:20px 0 6px 0; font-size:13px; color:#55486b;'>
                                Estimated delivery: <strong>{data.OrderDate.AddDays(7):dd MMM yyyy} – {data.OrderDate.AddDays(14):dd MMM yyyy}</strong>
                            </p>
                            <p style='margin:0; font-size:12px; color:#827599;'>
                                This is an automated order confirmation email from Book Haven. Happy Reading!
                            </p>
                        </div>
                    </div>
                </div>";
        }

        public static string BuildCancellationEmailHtml(
            string heading,
            string subtitle,
            int orderId,
            string customerName,
            string orderStatus,
            string paymentStatus,
            double cancelledAmount,
            double remainingOrderTotal,
            bool refundProcessed,
            string reason,
            IEnumerable<OrderEmailLineItem> cancelledItems)
        {
            string Enc(string value) => WebUtility.HtmlEncode(value ?? string.Empty);

            var rows = new StringBuilder();
            foreach (var item in cancelledItems ?? Enumerable.Empty<OrderEmailLineItem>())
            {
                double lineTotal = item.Quantity * item.UnitPrice;
                rows.Append($@"
                    <tr>
                        <td style='padding:10px 12px; border-bottom:1px solid #efe9fa; color:#28124d; font-size:14px;'>
                            <strong>{Enc(item.Title)}</strong>
                            {(string.IsNullOrWhiteSpace(item.Author) ? "" : $"<br/><span style='color:#6b5f80; font-size:12px;'>by {Enc(item.Author)}</span>")}
                        </td>
                        <td style='padding:10px 12px; border-bottom:1px solid #efe9fa; text-align:center; color:#28124d; font-size:14px;'>{item.Quantity}</td>
                        <td style='padding:10px 12px; border-bottom:1px solid #efe9fa; text-align:right; color:#4a1d8c; font-weight:bold; font-size:14px;'>&#8377;{lineTotal:N2}</td>
                    </tr>");
            }

            string itemsSection = rows.Length > 0
                ? $@"
                    <table style='width:100%; border-collapse:collapse; margin-top:16px; border:1px solid #e7dff4;'>
                        <thead>
                            <tr style='background:#f3eefb; color:#4a1d8c; font-size:12px; text-transform:uppercase;'>
                                <th style='padding:10px 12px; text-align:left;'>Affected Book</th>
                                <th style='padding:10px 12px; text-align:center;'>Qty</th>
                                <th style='padding:10px 12px; text-align:right;'>Amount</th>
                            </tr>
                        </thead>
                        <tbody>
                            {rows}
                        </tbody>
                    </table>"
                : string.Empty;

            string reasonBlock = string.IsNullOrWhiteSpace(reason)
                ? string.Empty
                : $"<p style='margin:6px 0 0 0; font-size:13px; color:#55486b;'><b>Reason:</b> {Enc(reason)}</p>";

            string refundLine = refundProcessed
                ? $"<p style='margin:4px 0; color:#216e54;'><b>Refund Initiated:</b> &#8377;{cancelledAmount:N2} (credited back to original payment method)</p>"
                : $"<p style='margin:4px 0;'><b>Cancelled Amount:</b> &#8377;{cancelledAmount:N2} (no payment collected)</p>";

            return $@"
                <div style='font-family:Segoe UI,Arial,sans-serif; background:#f8f6fc; padding:24px 12px;'>
                    <div style='max-width:640px; margin:0 auto; background:#ffffff; border:1px solid #e7dff4; border-radius:16px; overflow:hidden;'>
                        <div style='background:linear-gradient(135deg,#240d47,#4a1d8c,#7338c9); padding:24px; text-align:center; color:#ffffff;'>
                            <div style='font-size:11px; letter-spacing:2px; text-transform:uppercase; color:#e9d8fd; margin-bottom:6px;'>Book Haven · Order Update</div>
                            <h2 style='margin:0; font-size:22px;'>{Enc(heading)}</h2>
                            <p style='margin:6px 0 0 0; font-size:13px; color:#f3e8ff;'>Order #{orderId}</p>
                        </div>

                        <div style='padding:24px; color:#28124d;'>
                            <p style='margin-top:0; font-size:15px;'>Dear <strong>{Enc(string.IsNullOrWhiteSpace(customerName) ? "Customer" : customerName)}</strong>,</p>
                            <p style='font-size:14px; color:#55486b; line-height:1.6;'>{Enc(subtitle)}</p>

                            <div style='background:#fbf9fe; border:1px solid #e7dff4; border-radius:10px; padding:14px 16px; font-size:13px;'>
                                <p style='margin:4px 0;'><b>Order ID:</b> #{orderId}</p>
                                <p style='margin:4px 0;'><b>Updated Order Status:</b> {Enc(orderStatus)}</p>
                                <p style='margin:4px 0;'><b>Payment Status:</b> {Enc(paymentStatus)}</p>
                                {refundLine}
                                <p style='margin:4px 0;'><b>Remaining Order Balance:</b> &#8377;{remainingOrderTotal:N2}</p>
                                {reasonBlock}
                            </div>

                            {itemsSection}

                            <p style='margin:20px 0 0 0; font-size:12px; color:#827599;'>
                                Thank you for choosing Book Haven. Reach out anytime if you need assistance.
                            </p>
                        </div>
                    </div>
                </div>";
        }
    }
}
