// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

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

public class ForgotPasswordModel : PageModel
{
    internal const string OtpSessionKey = "ForgotPasswordOtpState";
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;

    public ForgotPasswordModel(UserManager<ApplicationUser> userManager, IEmailSender emailSender)
    {
        _userManager = userManager;
        _emailSender = emailSender;
    }

    [BindProperty]
    public InputModel Input { get; set; } = default!;

    public class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = default!;
    }

    public class OtpSessionState
    {
        public string Email { get; set; } = string.Empty;
        public string OtpHash { get; set; } = string.Empty;
        public DateTime ExpiresUtc { get; set; }
        public int Attempts { get; set; }
        public bool Verified { get; set; }
        public DateTime? VerifiedExpiresUtc { get; set; }
    }

    internal static string ComputeOtpHash(string email, string otp)
    {
        string normalized = $"{email.Trim().ToLowerInvariant()}:{otp.Trim()}";
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(hash);
    }

    internal static async Task SendOtpEmailAsync(IEmailSender emailSender, string email, string otp)
    {
        string emailBody = $@"
            <div style='font-family:Segoe UI,Arial,sans-serif; background:#f8f6fc; padding:24px 12px;'>
                <div style='max-width:560px; margin:0 auto; background:#ffffff; border:1px solid #e7dff4; border-radius:16px; overflow:hidden;'>
                    <div style='background:linear-gradient(135deg,#240d47,#4a1d8c,#7338c9); padding:26px 24px; text-align:center; color:#ffffff;'>
                        <div style='font-size:11px; letter-spacing:2px; text-transform:uppercase; color:#e9d8fd; margin-bottom:6px;'>Book Haven · Password Recovery</div>
                        <h2 style='margin:0; font-size:22px;'>Your Password Reset OTP</h2>
                    </div>
                    <div style='padding:26px 24px; color:#28124d; text-align:center;'>
                        <p style='margin-top:0; font-size:15px; text-align:left;'>Hello,</p>
                        <p style='font-size:14px; color:#55486b; line-height:1.65; text-align:left;'>
                            Use the 6-digit One-Time Password (OTP) below to reset your Book Haven account password:
                        </p>
                        <div style='margin:24px auto; padding:18px 24px; background:#f3eefb; border:2px dashed #7338c9; border-radius:14px; display:inline-block;'>
                            <span style='font-size:32px; font-weight:800; letter-spacing:8px; color:#4a1d8c;'>{otp}</span>
                        </div>
                        <p style='font-size:13px; color:#55486b; margin-bottom:8px;'>
                            This OTP is valid for <strong>10 minutes</strong>.
                        </p>
                        <p style='font-size:12px; color:#827599; line-height:1.6; text-align:left;'>
                            If you did not request this password reset, you can safely ignore this email.
                        </p>
                    </div>
                </div>
            </div>";

        await emailSender.SendEmailAsync(
            email,
            "Password Reset OTP",
            emailBody);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        string email = Input.Email.Trim();
        var user = await _userManager.FindByEmailAsync(email);

        if (user != null)
        {
            string otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

            var state = new OtpSessionState
            {
                Email = email.ToLowerInvariant(),
                OtpHash = ComputeOtpHash(email, otp),
                ExpiresUtc = DateTime.UtcNow.AddMinutes(10),
                Attempts = 0
            };

            HttpContext.Session.SetString(OtpSessionKey, JsonSerializer.Serialize(state));

            try
            {
                await SendOtpEmailAsync(_emailSender, email, otp);
            }
            catch (Exception ex)
            {
                Console.WriteLine("FORGOT PASSWORD OTP EMAIL ERROR: " + ex);
                HttpContext.Session.Remove(OtpSessionKey);
                ModelState.AddModelError(string.Empty, "Unable to send the OTP email right now. Please check email settings and try again.");
                return Page();
            }
        }
        else
        {
            HttpContext.Session.Remove(OtpSessionKey);
        }

        TempData["OtpSentMessage"] = "If an account exists for that email, a 6-digit OTP has been sent.";
        return RedirectToPage("./VerifyOtp", new { email });
    }
}
