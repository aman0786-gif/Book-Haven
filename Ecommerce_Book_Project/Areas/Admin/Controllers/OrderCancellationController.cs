using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Ecommerce_Book_Project.DataAccess.Repository.IRepository;
using Ecommerce_Book_Project.Models;
using Ecommerce_Book_Project.Services;
using Ecommerce_Book_Project.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce_Book_Project.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.Role_Admin)]
    public class OrderCancellationController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailSender _emailSender;
        private readonly OrderRefundService _orderRefundService;

        public OrderCancellationController(
            IUnitOfWork unitOfWork,
            IEmailSender emailSender,
            OrderRefundService orderRefundService)
        {
            _unitOfWork = unitOfWork;
            _emailSender = emailSender;
            _orderRefundService = orderRefundService;
        }

        public IActionResult Index(string search = null)
        {
            var orders = _unitOfWork.OrderHeader
                .GetAll(
                    x => x.OrderStatus != SD.OrderStatusCancelled &&
                         x.OrderStatus != SD.OrderStatusRefunded &&
                         x.PaymentStatus != SD.PaymentStatusRejected,
                    orderBy: q => q.OrderByDescending(o => o.Orderdate),
                    includeProperties: "ApplicationUser"
                )
                .ToList();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                orders = orders.Where(o =>
                    o.Id.ToString().Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrWhiteSpace(o.Name) && o.Name.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(o.PhoneNumber) && o.PhoneNumber.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(o.ApplicationUser?.Email) && o.ApplicationUser.Email.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(o.OrderStatus) && o.OrderStatus.Contains(term, StringComparison.OrdinalIgnoreCase))
                ).ToList();
            }

            ViewBag.Search = search;
            return View(orders);
        }

        [HttpGet]
        public IActionResult Search(int id)
        {
            var order = _unitOfWork.OrderHeader.FirstOrDefault(
                x => x.Id == id,
                includeProperties: "ApplicationUser"
            );

            if (order == null)
            {
                TempData["error"] = $"Order #{id} not found!";
                return RedirectToAction(nameof(Index));
            }

            var orderDetails = _unitOfWork.OrderDetail.GetAll(
                x => x.OrderHeaderId == id,
                includeProperties: "Product,Product.Category,Product.CoverType"
            ).ToList();

            ViewBag.OrderDetails = orderDetails;
            ViewBag.Gateway = OrderRefundService.DetectGateway(order.TransactionId);

            return View("Details", order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelBook(int orderDetailId, string cancelReason = null)
        {
            var item = _unitOfWork.OrderDetail.FirstOrDefault(
                x => x.Id == orderDetailId,
                includeProperties: "Product,OrderHeader.ApplicationUser"
            );

            if (item == null)
            {
                TempData["error"] = "Book item not found or already cancelled!";
                return RedirectToAction(nameof(Index));
            }

            var order = item.OrderHeader;

            if (order.OrderStatus == SD.OrderStatusCancelled ||
                order.OrderStatus == SD.OrderStatusRefunded)
            {
                TempData["error"] = "This order is already completely cancelled.";
                return RedirectToAction(nameof(Search), new { id = order.Id });
            }

            bool isPaid =
                order.PaymentStatus == SD.PaymentStatusApproved ||
                order.PaymentStatus == SD.PaymentStatusPartiallyRefunded;

            bool isPayLaterOrPending =
                order.PaymentStatus == SD.PaymentStatusDelayPayment ||
                order.PaymentStatus == SD.PaymentStatusPending;

            if (!isPaid && !isPayLaterOrPending)
            {
                TempData["error"] = "This order payment status cannot be cancelled.";
                return RedirectToAction(nameof(Search), new { id = order.Id });
            }

            double refundAmount = item.Price * item.Count;

            if (isPaid && refundAmount > 0)
            {
                var refundResult = await _orderRefundService.RefundAsync(order, refundAmount);
                if (!refundResult.Success)
                {
                    TempData["error"] = refundResult.Message;
                    return RedirectToAction(nameof(Search), new { id = order.Id });
                }
            }

            var cancelledItemInfo = new OrderEmailLineItem
            {
                Title = item.Product?.Title ?? "Book",
                Author = item.Product?.Author ?? "",
                Quantity = item.Count,
                UnitPrice = item.Price
            };

            _unitOfWork.OrderDetail.Remove(item);

            order.OrderTotal = Math.Max(0, order.OrderTotal - refundAmount);

            var remainingBooks = _unitOfWork.OrderDetail.GetAll(
                x => x.OrderHeaderId == order.Id && x.Id != orderDetailId
            ).Count();

            if (remainingBooks == 0)
            {
                order.OrderStatus = SD.OrderStatusCancelled;
                order.PaymentStatus = isPaid
                    ? SD.PaymentStatusRefunded
                    : SD.PaymentStatusCancelled;
            }
            else
            {
                order.OrderStatus = SD.OrderStatusPartiallyCancelled;
                if (isPaid)
                {
                    order.PaymentStatus = SD.PaymentStatusPartiallyRefunded;
                }
            }

            _unitOfWork.OrderHeader.Update(order);
            _unitOfWork.Save();

            try
            {
                string email = order.ApplicationUser?.Email;
                if (!string.IsNullOrWhiteSpace(email))
                {
                    string html = OrderEmailBuilder.BuildCancellationEmailHtml(
                        heading: "Book Cancellation Confirmation",
                        subtitle: $"Your book \"{cancelledItemInfo.Title}\" (Qty: {cancelledItemInfo.Quantity}) from Order #{order.Id} has been cancelled.",
                        orderId: order.Id,
                        customerName: order.Name,
                        orderStatus: order.OrderStatus,
                        paymentStatus: order.PaymentStatus,
                        cancelledAmount: refundAmount,
                        remainingOrderTotal: order.OrderTotal,
                        refundProcessed: isPaid,
                        reason: cancelReason,
                        cancelledItems: new[] { cancelledItemInfo }
                    );

                    await _emailSender.SendEmailAsync(
                        email,
                        $"Book Cancellation Confirmation - Order #{order.Id}",
                        html
                    );
                }
            }
            catch
            {
                TempData["warning"] = "Book cancelled and updated, but confirmation email could not be sent.";
                return RedirectToAction(nameof(Search), new { id = order.Id });
            }

            TempData["success"] = isPaid
                ? $"Book cancelled and ₹{refundAmount:N2} refund initiated via {OrderRefundService.DetectGateway(order.TransactionId)}!"
                : "Book removed from order successfully!";

            return RedirectToAction(nameof(Search), new { id = order.Id });
        }
    }
}
