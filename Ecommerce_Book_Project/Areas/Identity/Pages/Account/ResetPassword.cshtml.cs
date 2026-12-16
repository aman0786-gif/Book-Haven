// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Threading.Tasks;
using Ecommerce_Book_Project.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ecommerce_Book_Project.Areas.Identity.Pages.Account;

public class ResetPasswordModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;

    public ResetPasswordModel(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string VerifiedEmail { get; set; } = string.Empty;

    public class InputModel
    {
        [Required]
        [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "New Password")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Confirm New Password")]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    private ForgotPasswordModel.OtpSessionState GetVerifiedState()
    {
        string rawState = HttpContext.Session.GetString(ForgotPasswordModel.OtpSessionKey);
        if (string.IsNullOrWhiteSpace(rawState))
            return null;

        try
        {
            var state = JsonSerializer.Deserialize<ForgotPasswordModel.OtpSessionState>(rawState);
            if (state == null ||
                !state.Verified ||
                !state.VerifiedExpiresUtc.HasValue ||
                DateTime.UtcNow > state.VerifiedExpiresUtc.Value)
            {
                return null;
            }
            return state;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public IActionResult OnGet()
    {
        var state = GetVerifiedState();
        if (state == null)
        {
            TempData["OtpErrorMessage"] = "Please verify your email OTP before resetting your password.";
            return RedirectToPage("./ForgotPassword");
        }

        VerifiedEmail = state.Email;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var state = GetVerifiedState();
        if (state == null)
        {
            TempData["OtpErrorMessage"] = "Your OTP verification session expired. Please request a new OTP.";
            return RedirectToPage("./ForgotPassword");
        }

        VerifiedEmail = state.Email;

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await _userManager.FindByEmailAsync(state.Email);
        if (user == null)
        {
            HttpContext.Session.Remove(ForgotPasswordModel.OtpSessionKey);
            ModelState.AddModelError(string.Empty, "Account could not be found.");
            return Page();
        }

        string resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, resetToken, Input.Password);

        if (result.Succeeded)
        {
            HttpContext.Session.Remove(ForgotPasswordModel.OtpSessionKey);
            return RedirectToPage("./ResetPasswordConfirmation");
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return Page();
    }
}
