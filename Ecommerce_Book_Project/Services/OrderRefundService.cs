using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Ecommerce_Book_Project.Models;
using Ecommerce_Book_Project.Utility;
using Microsoft.Extensions.Options;
using Stripe;

namespace Ecommerce_Book_Project.Services
{
    /// <summary>
    /// Processes partial or full refunds cleanly across both Razorpay and Stripe payments.
    /// </summary>
    public class OrderRefundService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly RazorpaySettings _razorpaySettings;

        public OrderRefundService(
            IHttpClientFactory httpClientFactory,
            IOptions<RazorpaySettings> razorpaySettings)
        {
            _httpClientFactory = httpClientFactory;
            _razorpaySettings = razorpaySettings.Value;
        }

        public static string DetectGateway(string transactionId)
        {
            if (string.IsNullOrWhiteSpace(transactionId))
                return "None";
            if (transactionId.StartsWith("pay_", StringComparison.OrdinalIgnoreCase))
                return "Razorpay";
            if (transactionId.StartsWith("pi_", StringComparison.OrdinalIgnoreCase) ||
                transactionId.StartsWith("ch_", StringComparison.OrdinalIgnoreCase))
                return "Stripe";
            return "Online";
        }

        public async Task<(bool Success, string Message)> RefundAsync(OrderHeader order, double refundAmount)
        {
            if (order == null)
                return (false, "Order record not found.");

            if (refundAmount <= 0)
                return (true, "No monetary refund needed.");

            if (string.IsNullOrWhiteSpace(order.TransactionId))
                return (false, "Payment transaction ID was not found for this order.");

            long amountInSmallestUnit = Convert.ToInt64(
                Math.Round(refundAmount * 100, MidpointRounding.AwayFromZero)
            );

            if (amountInSmallestUnit <= 0)
                return (true, "No monetary refund needed.");

            if (order.TransactionId.StartsWith("pay_", StringComparison.OrdinalIgnoreCase))
            {
                return await RefundRazorpayAsync(order.TransactionId, amountInSmallestUnit);
            }

            return await RefundStripeAsync(order.TransactionId, amountInSmallestUnit);
        }

        private async Task<(bool Success, string Message)> RefundRazorpayAsync(string paymentId, long amountInPaise)
        {
            if (string.IsNullOrWhiteSpace(_razorpaySettings.KeyId) ||
                string.IsNullOrWhiteSpace(_razorpaySettings.KeySecret) ||
                _razorpaySettings.KeyId.StartsWith("REPLACE_WITH_", StringComparison.OrdinalIgnoreCase) ||
                _razorpaySettings.KeySecret.StartsWith("REPLACE_WITH_", StringComparison.OrdinalIgnoreCase))
            {
                return (false, "Razorpay API keys are not configured.");
            }

            try
            {
                var client = _httpClientFactory.CreateClient();
                var authBytes = Encoding.ASCII.GetBytes($"{_razorpaySettings.KeyId}:{_razorpaySettings.KeySecret}");
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Basic", Convert.ToBase64String(authBytes));

                var payload = JsonSerializer.Serialize(new { amount = amountInPaise });
                var content = new StringContent(payload, Encoding.UTF8, "application/json");
                var url = $"https://api.razorpay.com/v1/payments/{Uri.EscapeDataString(paymentId)}/refund";

                var response = await client.PostAsync(url, content);
                var body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (true, "Razorpay refund processed successfully.");
                }

                string errorDetail = $"HTTP {(int)response.StatusCode}";
                try
                {
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("error", out var err) &&
                        err.TryGetProperty("description", out var desc))
                    {
                        errorDetail = desc.GetString() ?? errorDetail;
                    }
                }
                catch
                {
                    // Fallback to status code message when response is not JSON
                }

                return (false, "Razorpay refund failed: " + errorDetail);
            }
            catch (Exception ex)
            {
                return (false, "Razorpay refund error: " + ex.Message);
            }
        }

        private static async Task<(bool Success, string Message)> RefundStripeAsync(string transactionId, long amountInCents)
        {
            try
            {
                var refundService = new RefundService();
                var options = new RefundCreateOptions
                {
                    Amount = amountInCents
                };

                if (transactionId.StartsWith("ch_", StringComparison.OrdinalIgnoreCase))
                {
                    options.Charge = transactionId;
                }
                else
                {
                    options.PaymentIntent = transactionId;
                }

                var refund = await refundService.CreateAsync(options);
                if (refund.Status == "succeeded" || refund.Status == "pending")
                {
                    return (true, "Stripe refund processed successfully.");
                }

                return (false, "Stripe refund is not completed. Status: " + refund.Status);
            }
            catch (StripeException ex)
            {
                return (false, "Stripe refund failed: " + ex.Message);
            }
            catch (Exception ex)
            {
                return (false, "Refund failed: " + ex.Message);
            }
        }
    }
}
