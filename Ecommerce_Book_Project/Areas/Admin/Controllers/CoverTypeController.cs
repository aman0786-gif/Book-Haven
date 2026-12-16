using Ecommerce_Book_Project.DataAccess.Repository.IRepository;
using Ecommerce_Book_Project.Models;
using Ecommerce_Book_Project.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce_Book_Project.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles =SD.Role_Admin+","+SD.Role_Employee)]
    public class CoverTypeController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        public CoverTypeController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }
        public IActionResult Index()
        {
            return View();
        }
        public IActionResult Upsert(int? id)
        {
            CoverType coverTpye = new CoverType();
            if (id == null) return View(coverTpye);
           coverTpye = _unitOfWork.CoverType.Get(id.GetValueOrDefault());
            if (coverTpye == null) return BadRequest();
            return View(coverTpye);

        }
        [HttpPost]
        public IActionResult Upsert(CoverType coverTpye)
        {
            if (coverTpye == null) return BadRequest();
            if (!ModelState.IsValid) return View(coverTpye);
            if (coverTpye.Id == 0)
                _unitOfWork.CoverType.Add(coverTpye);
            else
                _unitOfWork.CoverType.Update(coverTpye);
            _unitOfWork.Save();
            return RedirectToAction(nameof(Index));

        }
        #region APIs
        [HttpGet]
        public IActionResult GetAll()
        {
            return Json(new { data = _unitOfWork.CoverType.GetAll() });
        }
        [HttpDelete]
        public IActionResult Delete(int id)
        {
            var coverTypeInDb = _unitOfWork.CoverType.Get(id);
            if (coverTypeInDb == null)
                return Json(new { success = false, message = "Unable To Delete Data" });
            _unitOfWork.CoverType.Remove(coverTypeInDb);
            _unitOfWork.Save();
            return Json(new { success = true, message = "Data Delete Successfully" });
            
            
        }
        #endregion
    }
}
