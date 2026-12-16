using System;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Ecommerce_Book_Project.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ecommerce_Book_Project.Areas.Identity.Pages.Account;

public class VerifyOtpModel : PageModel
{
    private const int MaxOtpAttempts = 5;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;

    public VerifyOtpModel(UserManager<ApplicationUser> userManager, IEmailSender emailSender)
    {
        _userManager = userManager;
        _emailSender = emailSender;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter the 6-digit OTP.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "OTP must be a 6-digit number.")]
        [Display(Name = "6-Digit OTP")]
        public string Otp { get; set; } = string.Empty;
    }

    public IActionResult OnGet(string email = null)
    {
        Input = new InputModel
        {
            Email = email?.Trim() ?? string.Empty
        };
        return Page();
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        string email = Input.Email.Trim();
        string rawState = HttpContext.Session.GetString(ForgotPasswordModel.OtpSessionKey);

        if (string.IsNullOrWhiteSpace(rawState))
        {
            ModelState.AddModelError(string.Empty, "No active OTP found or your session expired. Please request a new OTP.");
            return Page();
        }

        ForgotPasswordModel.OtpSessionState state;
        try
        {
            state = JsonSerializer.Deserialize<ForgotPasswordModel.OtpSessionState>(rawState);
        }
        catch (JsonException)
        {
            state = null;
        }

        if (state == null || !string.Equals(state.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(string.Empty, "Invalid OTP for this email address. Please request a new OTP.");
            return Page();
        }

        if (DateTime.UtcNow > state.ExpiresUtc)
        {
            HttpContext.Session.Remove(ForgotPasswordModel.OtpSessionKey);
            ModelState.AddModelError(string.Empty, "Your OTP has expired. Please request a new OTP.");
            return Page();
        }

        if (state.Attempts >= MaxOtpAttempts)
        {
            HttpContext.Session.Remove(ForgotPasswordModel.OtpSessionKey);
            ModelState.AddModelError(string.Empty, "Too many invalid OTP attempts. Please request a new OTP.");
            return Page();
        }

        string enteredHash = ForgotPasswordModel.ComputeOtpHash(email, Input.Otp);
        byte[] expectedBytes = Encoding.UTF8.GetBytes(state.OtpHash);
        byte[] enteredBytes = Encoding.UTF8.GetBytes(enteredHash);

        bool otpValid = expectedBytes.Length == enteredBytes.Length &&
                        CryptographicOperations.FixedTimeEquals(expectedBytes, enteredBytes);

        if (!otpValid)
        {
            state.Attempts += 1;
            if (state.Attempts >= MaxOtpAttempts)
            {
                HttpContext.Session.Remove(ForgotPasswordModel.OtpSessionKey);
                ModelState.AddModelError(string.Empty, "Too many invalid OTP attempts. Please request a new OTP.");
            }
            else
            {
                HttpContext.Session.SetString(ForgotPasswordModel.OtpSessionKey, JsonSerializer.Serialize(state));
                ModelState.AddModelError("Input.Otp", $"Invalid OTP. {MaxOtpAttempts - state.Attempts} attempt(s) remaining.");
            }
            return Page();
        }

        state.Verified = true;
        state.VerifiedExpiresUtc = DateTime.UtcNow.AddMinutes(10);
        HttpContext.Session.SetString(ForgotPasswordModel.OtpSessionKey, JsonSerializer.Serialize(state));

        TempData["OtpVerifiedMessage"] = "OTP verified! Please create your new password.";
        return RedirectToPage("./ResetPassword");
    }

    public async Task<IActionResult> OnPostResendOtpAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return RedirectToPage("./ForgotPassword");
        }

        string trimmedEmail = email.Trim();
        var user = await _userManager.FindByEmailAsync(trimmedEmail);

        if (user != null)
        {
            string otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

            var state = new ForgotPasswordModel.OtpSessionState
            {
                Email = trimmedEmail.ToLowerInvariant(),
                OtpHash = ForgotPasswordModel.ComputeOtpHash(trimmedEmail, otp),
                ExpiresUtc = DateTime.UtcNow.AddMinutes(10),
                Attempts = 0,
                Verified = false,
                VerifiedExpiresUtc = null
            };

            HttpContext.Session.SetString(ForgotPasswordModel.OtpSessionKey, JsonSerializer.Serialize(state));

            try
            {
                await ForgotPasswordModel.SendOtpEmailAsync(_emailSender, trimmedEmail, otp);
            }
            catch (Exception ex)
            {
                Console.WriteLine("RESEND OTP ERROR: " + ex);
                TempData["OtpErrorMessage"] = "Unable to resend OTP email right now. Please try again.";
                return RedirectToPage("./VerifyOtp", new { email = trimmedEmail });
            }
        }

        TempData["OtpSentMessage"] = "A new 6-digit OTP has been sent to your email.";
        return RedirectToPage("./VerifyOtp", new { email = trimmedEmail });
    }
}
