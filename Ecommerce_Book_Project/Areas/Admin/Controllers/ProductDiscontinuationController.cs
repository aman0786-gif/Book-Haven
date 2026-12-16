using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Ecommerce_Book_Project.DataAccess.Repository.IRepository;
using Ecommerce_Book_Project.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce_Book_Project.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.Role_Admin)]
    public class ProductDiscontinuationController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailSender _emailSender;

        public ProductDiscontinuationController(
            IUnitOfWork unitOfWork,
            IEmailSender emailSender)
        {
            _unitOfWork = unitOfWork;
            _emailSender = emailSender;
        }

        public IActionResult Index(string search = null, bool onlyWithPending = false)
        {
            var pendingDetails = _unitOfWork.OrderDetail.GetAll(
                x => x.OrderHeader.PaymentStatus == SD.PaymentStatusPending &&
                     x.OrderHeader.OrderStatus != SD.OrderStatusCancelled &&
                     x.OrderHeader.OrderStatus != SD.OrderStatusRefunded,
                includeProperties: "OrderHeader"
            ).ToList();

            var pendingStats = pendingDetails
                .GroupBy(x => x.ProductId)
                .ToDictionary(
                    g => g.Key,
                    g => new[] { g.Select(i => i.OrderHeaderId).Distinct().Count(), g.Sum(i => i.Count) }
                );

            var products = _unitOfWork.Product
                .GetAll(includeProperties: "Category,CoverType")
                .Where(p =>
                    string.IsNullOrWhiteSpace(search) ||
                    (!string.IsNullOrWhiteSpace(p.Title) && p.Title.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(p.Author) && p.Author.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(p.ISBN) && p.ISBN.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)))
                .ToList();

            if (onlyWithPending)
            {
                products = products.Where(p => pendingStats.ContainsKey(p.Id)).ToList();
            }

            products = products
                .OrderByDescending(p => pendingStats.ContainsKey(p.Id) ? pendingStats[p.Id][0] : 0)
                .ThenBy(p => p.Title)
                .ToList();

            ViewBag.Search = search;
            ViewBag.OnlyWithPending = onlyWithPending;
            ViewBag.PendingStats = pendingStats;

            return View(products);
        }

        public IActionResult Orders(int id)
        {
            var product = _unitOfWork.Product.FirstOrDefault(
                p => p.Id == id,
                includeProperties: "Category,CoverType"
            );

            var orderDetails = _unitOfWork.OrderDetail.GetAll(
                x => x.ProductId == id &&
                     x.OrderHeader.PaymentStatus == SD.PaymentStatusPending &&
                     x.OrderHeader.OrderStatus != SD.OrderStatusCancelled &&
                     x.OrderHeader.OrderStatus != SD.OrderStatusRefunded,
                includeProperties: "Product,OrderHeader,OrderHeader.ApplicationUser"
            ).OrderByDescending(x => x.OrderHeader.Orderdate).ToList();

            ViewBag.ProductId = id;
            ViewBag.Product = product;

            return View(orderDetails);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Discontinue(int orderDetailId, string reason = null)
        {
            var item = _unitOfWork.OrderDetail.FirstOrDefault(
                x => x.Id == orderDetailId,
                includeProperties: "Product,OrderHeader,OrderHeader.ApplicationUser"
            );

            if (item == null)
            {
                TempData["error"] = "Order item not found or already discontinued!";
                return RedirectToAction(nameof(Index));
            }

            var order = item.OrderHeader;
            int productId = item.ProductId;

            if (order.PaymentStatus != SD.PaymentStatusPending)
            {
                TempData["error"] = "Only Pending Payment orders can be discontinued here!";
                return RedirectToAction(nameof(Orders), new { id = productId });
            }

            string bookName = item.Product?.Title ?? "Book";
            string authorName = item.Product?.Author ?? "";
            string customerEmail = order.ApplicationUser?.Email;
            double amount = item.Price * item.Count;

            var cancelledItem = new OrderEmailLineItem
            {
                Title = bookName,
                Author = authorName,
                Quantity = item.Count,
                UnitPrice = item.Price
            };

            _unitOfWork.OrderDetail.Remove(item);

            order.OrderTotal = Math.Max(0, order.OrderTotal - amount);

            var remainingCount = _unitOfWork.OrderDetail.GetAll(
                x => x.OrderHeaderId == order.Id && x.Id != orderDetailId
            ).Count();

            if (remainingCount == 0)
            {
                order.OrderStatus = SD.OrderStatusCancelled;
                order.PaymentStatus = SD.PaymentStatusCancelled;
            }
            else
            {
                order.OrderStatus = SD.OrderStatusPartiallyCancelled;
            }

            _unitOfWork.OrderHeader.Update(order);
            _unitOfWork.Save();

            try
            {
                if (!string.IsNullOrWhiteSpace(customerEmail))
                {
                    string html = OrderEmailBuilder.BuildCancellationEmailHtml(
                        heading: "Product Discontinuation Notice",
                        subtitle: $"We regret to inform you that \"{bookName}\" has been discontinued and removed from your pending payment order #{order.Id}. No payment was collected.",
                        orderId: order.Id,
                        customerName: order.Name,
                        orderStatus: order.OrderStatus,
                        paymentStatus: order.PaymentStatus,
                        cancelledAmount: amount,
                        remainingOrderTotal: order.OrderTotal,
                        refundProcessed: false,
                        reason: string.IsNullOrWhiteSpace(reason) ? "Title discontinued from catalog" : reason,
                        cancelledItems: new[] { cancelledItem }
                    );

                    await _emailSender.SendEmailAsync(
                        customerEmail,
                        $"Product Discontinued - Order #{order.Id}",
                        html
                    );
                }

                TempData["success"] = $"Discontinued \"{bookName}\" from Order #{order.Id}!";
            }
            catch
            {
                TempData["warning"] = $"Discontinued \"{bookName}\" from Order #{order.Id}, but confirmation email could not be sent.";
            }

            return RedirectToAction(nameof(Orders), new { id = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DiscontinueAll(int productId, string reason = null)
        {
            var items = _unitOfWork.OrderDetail.GetAll(
                x => x.ProductId == productId &&
                     x.OrderHeader.PaymentStatus == SD.PaymentStatusPending &&
                     x.OrderHeader.OrderStatus != SD.OrderStatusCancelled &&
                     x.OrderHeader.OrderStatus != SD.OrderStatusRefunded,
                includeProperties: "Product,OrderHeader,OrderHeader.ApplicationUser"
            ).ToList();

            if (!items.Any())
            {
                TempData["error"] = "No pending payment orders found for this book.";
                return RedirectToAction(nameof(Orders), new { id = productId });
            }

            var emailQueue = new List<(string Email, string Subject, string Html)>();
            var removedIds = items.Select(i => i.Id).ToHashSet();

            foreach (var item in items)
            {
                var order = item.OrderHeader;
                double amount = item.Price * item.Count;
                string bookName = item.Product?.Title ?? "Book";

                var cancelledLine = new OrderEmailLineItem
                {
                    Title = bookName,
                    Author = item.Product?.Author ?? "",
                    Quantity = item.Count,
                    UnitPrice = item.Price
                };

                _unitOfWork.OrderDetail.Remove(item);

                order.OrderTotal = Math.Max(0, order.OrderTotal - amount);

                int remainingForOrder = _unitOfWork.OrderDetail.GetAll(
                    x => x.OrderHeaderId == order.Id && !removedIds.Contains(x.Id)
                ).Count();

                if (remainingForOrder == 0)
                {
                    order.OrderStatus = SD.OrderStatusCancelled;
                    order.PaymentStatus = SD.PaymentStatusCancelled;
                }
                else
                {
                    order.OrderStatus = SD.OrderStatusPartiallyCancelled;
                }

                _unitOfWork.OrderHeader.Update(order);

                if (!string.IsNullOrWhiteSpace(order.ApplicationUser?.Email))
                {
                    string html = OrderEmailBuilder.BuildCancellationEmailHtml(
                        heading: "Product Discontinuation Notice",
                        subtitle: $"We regret to inform you that \"{bookName}\" has been discontinued and removed from your pending payment order #{order.Id}. No payment was collected.",
                        orderId: order.Id,
                        customerName: order.Name,
                        orderStatus: order.OrderStatus,
                        paymentStatus: order.PaymentStatus,
                        cancelledAmount: amount,
                        remainingOrderTotal: order.OrderTotal,
                        refundProcessed: false,
                        reason: string.IsNullOrWhiteSpace(reason) ? "Title discontinued from catalog" : reason,
                        cancelledItems: new[] { cancelledLine }
                    );
                    emailQueue.Add((order.ApplicationUser.Email, $"Product Discontinued - Order #{order.Id}", html));
                }
            }

            _unitOfWork.Save();

            int emailFailures = 0;
            foreach (var mail in emailQueue)
            {
                try
                {
                    await _emailSender.SendEmailAsync(mail.Email, mail.Subject, mail.Html);
                }
                catch
                {
                    emailFailures++;
                }
            }

            if (emailFailures > 0)
            {
                TempData["warning"] = $"Discontinued {items.Count} pending order item(s), but {emailFailures} email(s) failed to send.";
            }
            else
            {
                TempData["success"] = $"Discontinued {items.Count} pending order item(s) and notified all affected customers!";
            }

            return RedirectToAction(nameof(Orders), new { id = productId });
        }
    }
}
