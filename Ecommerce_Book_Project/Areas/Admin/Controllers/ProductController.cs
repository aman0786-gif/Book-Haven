using Ecommerce_Book_Project.DataAccess.Repository.IRepository;
using Ecommerce_Book_Project.Models;
using Ecommerce_Book_Project.Models.ViewModels;
using Ecommerce_Book_Project.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Ecommerce_Book_Project.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles =SD.Role_Admin+","+SD.Role_Employee)]
    public class ProductController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWebHostEnvironment _webHostEnvironment;
        public ProductController(IUnitOfWork unitOfWork, IWebHostEnvironment webHostEnvironment)
        {
            _unitOfWork = unitOfWork;
            _webHostEnvironment = webHostEnvironment;
        }
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Upsert(int? id)
        {
            ProductVM productVM = new ProductVM()
            {
                Product = new Product(),
                CategoryList = _unitOfWork.Category.GetAll().Select(cl => new SelectListItem()
                {
                    Text = cl.Name,
                    Value = cl.Id.ToString()
                }),
                CoverTypeList = _unitOfWork.CoverType.GetAll().Select(ct => new SelectListItem()
                {
                    Text = ct.Name,
                    Value = ct.Id.ToString()
                })
            };
            if (id == null) return View(productVM);
            productVM.Product = _unitOfWork.Product.Get(id.GetValueOrDefault());
            if (productVM.Product == null) return NotFound();
            return View(productVM);

        }
        [HttpPost]
        public IActionResult Upsert(ProductVM productVM)
        {
            if (ModelState.IsValid)
            {
                var webRootPath = !string.IsNullOrWhiteSpace(_webHostEnvironment.WebRootPath)
                    ? _webHostEnvironment.WebRootPath
                    : Path.Combine(_webHostEnvironment.ContentRootPath, "wwwroot");
                var files = HttpContext.Request.Form.Files;
                if (files.Count() > 0)
                {
                    var fileName = Guid.NewGuid().ToString();
                    var extension = Path.GetExtension(files[0].FileName);
                    var uploads = Path.Combine(webRootPath, "images", "products");
                    Directory.CreateDirectory(uploads);

                    if (productVM.Product.Id != 0)//edit case
                    {
                        var imageExists = _unitOfWork.Product.Get(productVM.Product.Id)?.ImageUrl;
                        productVM.Product.ImageUrl = imageExists;
                    }
                    DeleteExistingImage(webRootPath, productVM.Product.ImageUrl);

                    using (var fileStream = new FileStream(Path.Combine(uploads, fileName + extension), FileMode.Create))//fileStore
                    {
                        files[0].CopyTo(fileStream);
                    }

                    productVM.Product.ImageUrl = "/images/products/" + fileName + extension;
                }
                else
                {
                    if (productVM.Product.Id != 0)
                    {
                        var imageExists = _unitOfWork.Product.Get(productVM.Product.Id).ImageUrl;
                        productVM.Product.ImageUrl = imageExists;
                    }
                }
                if (productVM.Product.Id == 0)
                    _unitOfWork.Product.Add(productVM.Product);
                else
                    _unitOfWork.Product.Update(productVM.Product);
                _unitOfWork.Save();
                return RedirectToAction("Index");
            }
            else
            {
                productVM.Product ??= new Product();
                productVM.CategoryList = _unitOfWork.Category.GetAll().Select(cl => new SelectListItem()
                {
                    Text = cl.Name,
                    Value = cl.Id.ToString()
                });
                productVM.CoverTypeList = _unitOfWork.CoverType.GetAll().Select(cr => new SelectListItem()
                {
                    Text = cr.Name,
                    Value = cr.Id.ToString()
                });
                if (productVM.Product.Id != 0 && string.IsNullOrEmpty(productVM.Product.ImageUrl))
                {
                    var existing = _unitOfWork.Product.Get(productVM.Product.Id);
                    if (existing != null)
                        productVM.Product.ImageUrl = existing.ImageUrl;
                }
                return View(productVM);
            }
        }


        #region APIs
        [HttpGet]
        [Authorize(Roles = SD.Role_Admin)]
        public IActionResult ImageDiagnostics()
        {
            var webRoot = !string.IsNullOrWhiteSpace(_webHostEnvironment.WebRootPath)
                ? _webHostEnvironment.WebRootPath
                : Path.Combine(_webHostEnvironment.ContentRootPath, "wwwroot");
            var contentRootWwwroot = Path.Combine(_webHostEnvironment.ContentRootPath, "wwwroot");

            var folders = new[]
            {
                Path.Combine(webRoot, "images", "products"),
                Path.Combine(contentRootWwwroot, "images", "products"),
                Path.Combine(_webHostEnvironment.ContentRootPath, "images", "products")
            }
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(dir => new
            {
                directory = dir,
                exists = Directory.Exists(dir),
                files = Directory.Exists(dir)
                    ? Directory.GetFiles(dir).Select(f => new
                    {
                        name = Path.GetFileName(f),
                        sizeBytes = new FileInfo(f).Length
                    }).ToList()
                    : null
            })
            .ToList();

            var latestProducts = _unitOfWork.Product.GetAll()
                .OrderByDescending(p => p.Id)
                .Take(10)
                .Select(p =>
                {
                    var rel = SD.NormalizeImageUrl(p.ImageUrl).TrimStart('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
                    var resolvedInWebRoot = rel.Length > 0
                        ? Path.Combine(new[] { webRoot }.Concat(rel).ToArray())
                        : string.Empty;
                    return new
                    {
                        p.Id,
                        p.Title,
                        rawImageUrl = p.ImageUrl,
                        normalizedUrl = SD.NormalizeImageUrl(p.ImageUrl),
                        existsInWebRoot = !string.IsNullOrEmpty(resolvedInWebRoot) && System.IO.File.Exists(resolvedInWebRoot)
                    };
                })
                .ToList();

            return Json(new
            {
                contentRootPath = _webHostEnvironment.ContentRootPath,
                webRootPath = _webHostEnvironment.WebRootPath,
                effectiveWebRoot = webRoot,
                folders,
                latestProducts
            });
        }

        [HttpGet]
        public IActionResult GetAll()
        {
            return Json(new { data = _unitOfWork.Product.GetAll() });
        }
        [HttpDelete]
        public IActionResult Delete(int id)
        {
            var productInDb = _unitOfWork.Product.Get(id);
            if (productInDb == null)
                return Json(new
                {
                    success = false,
                    message = "Unable To Delete Data!!"
                });
            /*Image Delete Code*/
            DeleteExistingImage(_webHostEnvironment.WebRootPath, productInDb.ImageUrl);
            /*Image Delete Code*/
            _unitOfWork.Product.Remove(productInDb);
            _unitOfWork.Save();
            return Json(new { success = true, message = "Data Delete Successfully" });

        }

        private static void DeleteExistingImage(string webRootPath, string imageUrl)
        {
            if (string.IsNullOrWhiteSpace(webRootPath) || string.IsNullOrWhiteSpace(imageUrl))
                return;

            var segments = imageUrl.Replace('\\', '/').TrimStart('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length == 0)
                return;

            var imagePath = Path.Combine(new[] { webRootPath }.Concat(segments).ToArray());
            if (System.IO.File.Exists(imagePath))
            {
                System.IO.File.Delete(imagePath);
            }
        }
        #endregion
    }
}
