using System;
using System.Linq;
using System.Threading.Tasks;
using Ecommerce_Book_Project.DataAccess.Repository.IRepository;
using Ecommerce_Book_Project.Services;
using Ecommerce_Book_Project.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce_Book_Project.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.Role_Admin)]
    public class WholeOrderCancellationController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailSender _emailSender;
        private readonly OrderRefundService _orderRefundService;

        public WholeOrderCancellationController(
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
        public async Task<IActionResult> CancelEntireOrder(int orderId, string cancelReason = null)
        {
            var order = _unitOfWork.OrderHeader.FirstOrDefault(
                x => x.Id == orderId,
                includeProperties: "ApplicationUser"
            );

            if (order == null)
            {
                TempData["error"] = $"Order #{orderId} not found!";
                return RedirectToAction(nameof(Index));
            }

            if (order.OrderStatus == SD.OrderStatusCancelled ||
                order.OrderStatus == SD.OrderStatusRefunded)
            {
                TempData["error"] = "This order is already cancelled!";
                return RedirectToAction(nameof(Search), new { id = orderId });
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
                return RedirectToAction(nameof(Search), new { id = orderId });
            }

            double refundAmount = order.OrderTotal;

            if (isPaid && refundAmount > 0)
            {
                var refundResult = await _orderRefundService.RefundAsync(order, refundAmount);
                if (!refundResult.Success)
                {
                    TempData["error"] = refundResult.Message;
                    return RedirectToAction(nameof(Search), new { id = orderId });
                }
            }

            var orderItems = _unitOfWork.OrderDetail.GetAll(
                x => x.OrderHeaderId == orderId,
                includeProperties: "Product"
            ).Select(od => new OrderEmailLineItem
            {
                Title = od.Product?.Title ?? "Book",
                Author = od.Product?.Author ?? "",
                Quantity = od.Count,
                UnitPrice = od.Price
            }).ToList();

            order.OrderStatus = SD.OrderStatusCancelled;
            order.PaymentStatus = isPaid
                ? SD.PaymentStatusRefunded
                : SD.PaymentStatusCancelled;
            order.OrderTotal = 0;

            _unitOfWork.OrderHeader.Update(order);
            _unitOfWork.Save();

            try
            {
                if (!string.IsNullOrWhiteSpace(order.ApplicationUser?.Email))
                {
                    string html = OrderEmailBuilder.BuildCancellationEmailHtml(
                        heading: "Whole Order Cancellation Confirmation",
                        subtitle: $"Your complete order #{order.Id} has been cancelled.",
                        orderId: order.Id,
                        customerName: order.Name,
                        orderStatus: order.OrderStatus,
                        paymentStatus: order.PaymentStatus,
                        cancelledAmount: refundAmount,
                        remainingOrderTotal: 0,
                        refundProcessed: isPaid,
                        reason: cancelReason,
                        cancelledItems: orderItems
                    );

                    await _emailSender.SendEmailAsync(
                        order.ApplicationUser.Email,
                        $"Order Cancelled - #{order.Id}",
                        html
                    );
                }
            }
            catch
            {
                TempData["warning"] = "Entire order cancelled successfully, but confirmation email could not be sent.";
                return RedirectToAction(nameof(Search), new { id = orderId });
            }

            TempData["success"] = isPaid
                ? $"Entire order #{order.Id} cancelled and ₹{refundAmount:N2} refund initiated via {OrderRefundService.DetectGateway(order.TransactionId)}!"
                : $"Entire order #{order.Id} cancelled successfully!";

            return RedirectToAction(nameof(Search), new { id = orderId });
        }
    }
}
