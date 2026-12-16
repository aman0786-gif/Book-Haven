// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Ecommerce_Book_Project.DataAccess.Repository.IRepository;
using Ecommerce_Book_Project.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ecommerce_Book_Project.Areas.Identity.Pages.Account.Manage;

public class IndexModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IUnitOfWork _unitOfWork;

    public IndexModel(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IUnitOfWork unitOfWork)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _unitOfWork = unitOfWork;
    }

    [Display(Name = "Username")]
    public string? Username { get; set; }

    [Display(Name = "Email Address")]
    public string? Email { get; set; }

    public bool IsEmailConfirmed { get; set; }

    public string? RoleName { get; set; }

    public string? CompanyName { get; set; }

    [TempData]
    public string? StatusMessage { get; set; }

    [BindProperty]
    public InputModel Input { get; set; } = default!;

    public class InputModel
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string Name { get; set; } = string.Empty;

        [Phone]
        [Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }

        [StringLength(200)]
        [Display(Name = "Street Address")]
        public string? StreetAddress { get; set; }

        [StringLength(100)]
        [Display(Name = "City")]
        public string? City { get; set; }

        [StringLength(100)]
        [Display(Name = "State")]
        public string? State { get; set; }

        [StringLength(20)]
        [Display(Name = "Postal Code")]
        public string? PostalCode { get; set; }
    }

    private async Task LoadMetaAsync(ApplicationUser user)
    {
        Username = await _userManager.GetUserNameAsync(user);
        Email = await _userManager.GetEmailAsync(user);
        IsEmailConfirmed = await _userManager.IsEmailConfirmedAsync(user);

        var roles = await _userManager.GetRolesAsync(user);
        RoleName = roles.FirstOrDefault() ?? "Individual";

        CompanyName = user.CompanyId.HasValue
            ? _unitOfWork.Company.Get(user.CompanyId.Value)?.Name
            : null;
    }

    private async Task LoadAsync(ApplicationUser user)
    {
        await LoadMetaAsync(user);
        var phoneNumber = await _userManager.GetPhoneNumberAsync(user);

        Input = new InputModel
        {
            Name = user.Name ?? string.Empty,
            PhoneNumber = phoneNumber,
            StreetAddress = user.StreetAddress,
            City = user.City,
            State = user.State,
            PostalCode = user.PostalCode
        };
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
        }

        await LoadAsync(user);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
        }

        if (!ModelState.IsValid)
        {
            await LoadMetaAsync(user);
            return Page();
        }

        var normalizedPhone = Input.PhoneNumber?.Trim();
        var currentPhone = await _userManager.GetPhoneNumberAsync(user);
        if (normalizedPhone != currentPhone)
        {
            var setPhoneResult = await _userManager.SetPhoneNumberAsync(user, normalizedPhone);
            if (!setPhoneResult.Succeeded)
            {
                StatusMessage = "Error: Unexpected error when trying to set phone number.";
                return RedirectToPage();
            }
        }

        user.Name = Input.Name.Trim();
        user.StreetAddress = Input.StreetAddress?.Trim();
        user.City = Input.City?.Trim();
        user.State = Input.State?.Trim();
        user.PostalCode = Input.PostalCode?.Trim();

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            foreach (var error in updateResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            await LoadMetaAsync(user);
            return Page();
        }

        await _signInManager.RefreshSignInAsync(user);
        StatusMessage = "Your profile details have been updated successfully.";
        return RedirectToPage();
    }
}
