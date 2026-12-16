using System;
using System.Collections.Generic;
using System.Linq;
using Ecommerce_Book_Project.DataAccess.Data;
using Ecommerce_Book_Project.DataAccess.Repository.IRepository;
using Ecommerce_Book_Project.Models;
using Ecommerce_Book_Project.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce_Book_Project.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.Role_Admin)]
    public class UserController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IUnitOfWork _unitOfWork;

        public UserController(ApplicationDbContext context, IUnitOfWork unitOfWork)
        {
            _context = context;
            _unitOfWork = unitOfWork;
        }

        public IActionResult Index()
        {
            return View();
        }

        #region APIs
        [HttpGet]
        public IActionResult GetAll()
        {
            var userList = _context.ApplicationUsers.ToList();
            var roleLookup = _context.Roles
                .Where(r => r.Id != null)
                .ToDictionary(r => r.Id, r => r.Name ?? string.Empty);
            var userRoles = _context.UserRoles.ToList();
            var companyLookup = _unitOfWork.Company.GetAll()
                .ToDictionary(c => c.Id, c => c.Name ?? string.Empty);

            var result = new List<object>();

            foreach (var user in userList)
            {
                var roleNames = userRoles
                    .Where(ur => ur.UserId == user.Id)
                    .Select(ur => roleLookup.TryGetValue(ur.RoleId, out var roleName) ? roleName : null)
                    .Where(rn => !string.IsNullOrWhiteSpace(rn))
                    .ToList();

                // Exclude Admin users from the list
                if (roleNames.Contains(SD.Role_Admin))
                {
                    continue;
                }

                var resolvedRole = roleNames.Count > 0 ? string.Join(", ", roleNames) : "Individual";
                var resolvedCompany = user.CompanyId.HasValue && companyLookup.TryGetValue(user.CompanyId.Value, out var companyName)
                    ? companyName
                    : "";

                result.Add(new
                {
                    id = user.Id,
                    name = !string.IsNullOrWhiteSpace(user.Name) ? user.Name : (user.UserName ?? user.Email ?? "N/A"),
                    email = user.Email ?? "",
                    phoneNumber = user.PhoneNumber ?? "",
                    company = new { name = resolvedCompany },
                    role = resolvedRole,
                    lockoutEnd = user.LockoutEnd
                });
            }

            return Json(new { data = result });
        }

        [HttpPost]
        public IActionResult LockUnlock([FromBody] string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return Json(new
                {
                    success = false,
                    message = "Invalid user identifier."
                });
            }

            var userInDb = _unitOfWork.ApplicationUser.FirstOrDefault(u => u.Id == id);
            if (userInDb == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Something Went Wrong While Lock and Unlock User!!"
                });
            }

            bool isLocked;
            if (userInDb.LockoutEnd.HasValue && userInDb.LockoutEnd.Value > DateTimeOffset.UtcNow)
            {
                userInDb.LockoutEnd = DateTimeOffset.UtcNow;
                isLocked = false;
            }
            else
            {
                userInDb.LockoutEnd = DateTimeOffset.UtcNow.AddYears(100);
                isLocked = true;
            }

            _context.SaveChanges();
            return Json(new
            {
                success = true,
                message = isLocked ? "User Successfully Locked" : "User Successfully Unlocked"
            });
        }
        #endregion
    }
}
