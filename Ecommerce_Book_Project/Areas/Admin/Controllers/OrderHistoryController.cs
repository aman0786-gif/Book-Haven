using Ecommerce_Book_Project.DataAccess.Repository.IRepository;
using Ecommerce_Book_Project.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stripe.Climate;

namespace Ecommerce_Book_Project.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles =SD.Role_Admin)]
    public class OrderHistoryController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        public OrderHistoryController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }
        public IActionResult Index()
        {
            return View();
        }
        [HttpGet]
        public IActionResult GetAll(DateTime? fromDate, DateTime? toDate)
        {
            if (!fromDate.HasValue || !toDate.HasValue)
            {
                return Json(new { data = new List<object>() });
            }

            if (fromDate.Value >= toDate.Value)
            {
                return Json(new { data = new List<object>() });
            }

            var orders = _unitOfWork.OrderHeader.GetAll(
                x => x.Orderdate >= fromDate.Value.Date &&
                     x.Orderdate < toDate.Value.Date.AddDays(1),
                orderBy: x => x.OrderByDescending(o => o.Orderdate),
                includeProperties: "ApplicationUser"
            );

            var result = orders.Select(o => new
            {
                date = o.Orderdate.ToString("dd/MM/yyyy"),
                name = o.Name,
                email = o.ApplicationUser?.Email,
                amount = o.OrderTotal,
                phoneNo = o.PhoneNumber,
                id = o.Id
            });

            return Json(new { data = result });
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
    

