
using Ecommerce_Book_Project.DataAccess.Repository.IRepository;
using Ecommerce_Book_Project.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce_Book_Project.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.Role_Admin)]
    public class OrderSummaryController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public OrderSummaryController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public IActionResult Index()
        {
            var orders = _unitOfWork.OrderHeader.GetAll(
                includeProperties: "ApplicationUser"
            ).ToList();

            return View(orders);
        }

        [HttpGet]
        public IActionResult GetAll()
        {
            var orders = _unitOfWork.OrderHeader.GetAll(
                includeProperties: "ApplicationUser"
            );

            var result = orders
                .OrderByDescending(o => o.Orderdate)
                .Select(o => new
                {
                    id = o.Id,
                    name = o.Name,
                    date = o.Orderdate.ToString("dd/MM/yyyy"),
                    email = o.ApplicationUser?.Email,
                    phoneNo = o.PhoneNumber,
                    amount = o.OrderTotal,
                    month = o.Orderdate.ToString("MMMM yyyy"),
                    monthKey = o.Orderdate.ToString("yyyy-MM")
                })
                .ToList();

            var monthlySummary = result
                .GroupBy(o => o.monthKey)
                .OrderByDescending(g => g.Key)
                .Select(g => new
                {
                    month = g.First().month,
                    monthKey = g.Key,
                    orders = g.ToList(),

                    totalAmount = g.Sum(o => o.amount),

                    totalAmountWords = NumberToWords.Convert(
                        (long)Math.Round(
                            g.Sum(o => o.amount),
                            MidpointRounding.AwayFromZero
                        )
                    )
                })
                .ToList();

            var grandTotal = result.Sum(o => o.amount);

            var grandTotalWords = NumberToWords.Convert(
                (long)Math.Round(
                    grandTotal,
                    MidpointRounding.AwayFromZero
                )
            );

            return Json(new
            {
                data = monthlySummary,
                grandTotal = grandTotal,
                grandTotalWords = grandTotalWords
            });
        }

        public IActionResult Details(int id)
        {
            var order = _unitOfWork.OrderHeader.FirstOrDefault(
                x => x.Id == id,
                includeProperties: "ApplicationUser"
            );

            if (order == null)
            {
                return NotFound();
            }

            var orderDetails = _unitOfWork.OrderDetail.GetAll(
                x => x.OrderHeaderId == id,
                includeProperties: "Product"
            );

            ViewBag.OrderDetails = orderDetails;

            return View(order);
        }
    }
}
