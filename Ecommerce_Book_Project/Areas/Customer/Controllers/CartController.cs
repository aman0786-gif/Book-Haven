using Ecommerce_Book_Project.DataAccess.Repository.IRepository;
using Ecommerce_Book_Project.Models;
using Ecommerce_Book_Project.Models.ViewModels;
using Ecommerce_Book_Project.Utilities;
using Ecommerce_Book_Project.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Stripe;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
namespace Ecommerce_Book_Project.Areas.Customer.Controllers
{
    [Area("Customer")]
    [Authorize]
    public class CartController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITwilioService _twilioService;
        private readonly IEmailSender _emailSender;  //here email sender code
        private readonly UserManager<ApplicationUser> _userManager; // check user whos user is login
        private readonly RazorpaySettings _razorpaySettings;
        private readonly StripeSettings _stripeSettings;
        private readonly IHttpClientFactory _httpClientFactory;
        public CartController(
            IUnitOfWork unitOfWork,
            IEmailSender emailSender,
            UserManager<ApplicationUser> userManager,
            ITwilioService twilioService,
            IOptions<RazorpaySettings> razorpaySettings,
            IOptions<StripeSettings> stripeSettings,
            IHttpClientFactory httpClientFactory)
        {
            _unitOfWork = unitOfWork;
            _twilioService = twilioService;
            _userManager = userManager;
            _emailSender = emailSender;
            _razorpaySettings = razorpaySettings.Value;
            _stripeSettings = stripeSettings.Value;
            _httpClientFactory = httpClientFactory;
        }

        [BindProperty]
        public ShoppingCartVM shoppingCartVM { get; set; }
        // CART INDEX
        public IActionResult Index()
        {
            var claimIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimIdentity.FindFirst(ClaimTypes.NameIdentifier);
            if (claims == null)
            {
                shoppingCartVM = new ShoppingCartVM
                {
                    ListCart = new List<ShoppingCart>()
                };
                return View(shoppingCartVM);
            }
            shoppingCartVM = new ShoppingCartVM
            {
                ListCart = _unitOfWork.ShoppingCart.GetAll(
                    sc => sc.ApplicationUserId == claims.Value,
                    includeProperties: "Product,Product.Category,Product.CoverType"
                ),
                OrderHeader = new OrderHeader()
            };
            shoppingCartVM.OrderHeader.OrderTotal = 0;
            shoppingCartVM.OrderHeader.ApplicationUser =
                _unitOfWork.ApplicationUser.FirstOrDefault(
                    au => au.Id == claims.Value
                );
            bool isCompanyUser = User.IsInRole(SD.Role_Company);
            foreach (var list in shoppingCartVM.ListCart)
            {
                list.Price = SD.GetPriceForUser(
                    isCompanyUser,
                    list.Count,
                    list.Product.Price,
                    list.Product.Price50,
                    list.Product.Price100
                );
                shoppingCartVM.OrderHeader.OrderTotal +=
                    list.Count * list.Price;
                if (!string.IsNullOrEmpty(list.Product.Description) &&
                    list.Product.Description.Length > 100)
                {
                    list.Product.Description =
                        list.Product.Description.Substring(0, 99) + "...";
                }
            }
            return View(shoppingCartVM);
        }


        // PLUS
        public IActionResult plus(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var cart = _unitOfWork.ShoppingCart.FirstOrDefault(
                sc => sc.Id == id && sc.ApplicationUserId == userId);
            if (cart == null)
                return NotFound();

            cart.Count += 1;
            _unitOfWork.Save();
            return RedirectToAction(nameof(Index));
        }
        // MINUS
        public IActionResult minus(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var cart = _unitOfWork.ShoppingCart.FirstOrDefault(
                sc => sc.Id == id && sc.ApplicationUserId == userId);
            if (cart == null)
                return NotFound();

            if (cart.Count > 1)
            {
                cart.Count -= 1;
                _unitOfWork.Save();
            }
            return RedirectToAction(nameof(Index));
        }
        // SUMMARY - GET
        public IActionResult summary(List<int> ids)
        {
            var claimIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimIdentity.FindFirst(
                ClaimTypes.NameIdentifier
            );
            if (claims == null)
                return NotFound();
            if (ids == null || !ids.Any())
            {
                TempData["error"] =
                    "Please select at least one item.";
                return RedirectToAction(nameof(Index));
            }
            shoppingCartVM = new ShoppingCartVM
            {
                ListCart = _unitOfWork.ShoppingCart
                    .GetAll(
                        sp =>
                            sp.ApplicationUserId == claims.Value &&
                            ids.Contains(sp.Id),
                        includeProperties: "Product,Product.Category,Product.CoverType"
                    )
                    .ToList(),
                OrderHeader = new OrderHeader(),
                SelectedCartIds = ids
            };
            shoppingCartVM.OrderHeader.ApplicationUser =
                _unitOfWork.ApplicationUser.FirstOrDefault(
                    a => a.Id == claims.Value
                );
            bool isCompanyUser = User.IsInRole(SD.Role_Company);
            foreach (var list in shoppingCartVM.ListCart)
            {
                list.Price = SD.GetPriceForUser(
                    isCompanyUser,
                    list.Count,
                    list.Product.Price,
                    list.Product.Price50,
                    list.Product.Price100
                );
                shoppingCartVM.OrderHeader.OrderTotal +=
                    list.Price * list.Count;
                if (!string.IsNullOrEmpty(list.Product.Description) &&
                    list.Product.Description.Length > 100)
                {
                    list.Product.Description =
                        list.Product.Description.Substring(0, 99) + "...";
                }
            }
            shoppingCartVM.OrderHeader.Name =
                shoppingCartVM.OrderHeader.ApplicationUser.Name;
            shoppingCartVM.OrderHeader.StreetAddress =
                shoppingCartVM.OrderHeader.ApplicationUser.StreetAddress;
            shoppingCartVM.OrderHeader.City =
                shoppingCartVM.OrderHeader.ApplicationUser.City;
            shoppingCartVM.OrderHeader.State =
                shoppingCartVM.OrderHeader.ApplicationUser.State;
            shoppingCartVM.OrderHeader.PostalCode =
                shoppingCartVM.OrderHeader.ApplicationUser.PostalCode;
            shoppingCartVM.OrderHeader.PhoneNumber =
                shoppingCartVM.OrderHeader.ApplicationUser.PhoneNumber;
            return View(shoppingCartVM);
        }


        public class RazorpayOrderRequest
        {
            public List<int> SelectedCartIds { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> CreateRazorpayOrder([FromBody] RazorpayOrderRequest request)
        {
            var claimIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimIdentity.FindFirst(ClaimTypes.NameIdentifier);
            if (claims == null)
                return Unauthorized(new { success = false, message = "Please log in to continue." });

            if (request?.SelectedCartIds == null || !request.SelectedCartIds.Any())
                return BadRequest(new { success = false, message = "Please select at least one cart item." });

            if (string.IsNullOrWhiteSpace(_razorpaySettings?.KeyId) ||
                string.IsNullOrWhiteSpace(_razorpaySettings?.KeySecret) ||
                _razorpaySettings.KeyId.Contains("YOUR_KEY_ID", StringComparison.OrdinalIgnoreCase) ||
                _razorpaySettings.KeySecret.Contains("YOUR_RAZORPAY", StringComparison.OrdinalIgnoreCase) ||
                _razorpaySettings.KeyId.StartsWith("REPLACE_WITH_", StringComparison.OrdinalIgnoreCase) ||
                _razorpaySettings.KeySecret.StartsWith("REPLACE_WITH_", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Razorpay Test KeyId and KeySecret are not configured yet in appsettings.json."
                });
            }

            var cartItems = _unitOfWork.ShoppingCart
                .GetAll(
                    sc => sc.ApplicationUserId == claims.Value && request.SelectedCartIds.Contains(sc.Id),
                    includeProperties: "Product"
                )
                .ToList();

            if (!cartItems.Any())
                return BadRequest(new { success = false, message = "Selected cart items could not be found." });

            bool isCompanyUser = User.IsInRole(SD.Role_Company);
            double orderTotal = 0;
            foreach (var item in cartItems)
            {
                var unitPrice = SD.GetPriceForUser(
                    isCompanyUser,
                    item.Count,
                    item.Product.Price,
                    item.Product.Price50,
                    item.Product.Price100
                );
                orderTotal += unitPrice * item.Count;
            }

            long amountInPaise = Convert.ToInt64(Math.Round(orderTotal * 100, MidpointRounding.AwayFromZero));
            if (amountInPaise < 100)
                amountInPaise = 100;

            try
            {
                var client = _httpClientFactory.CreateClient();
                var credentials = Convert.ToBase64String(
                    Encoding.UTF8.GetBytes($"{_razorpaySettings.KeyId}:{_razorpaySettings.KeySecret}")
                );
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);

                var payload = new
                {
                    amount = amountInPaise,
                    currency = "INR",
                    receipt = $"rcpt_{Guid.NewGuid():N}".Substring(0, 20),
                    payment_capture = 1
                };

                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                var response = await client.PostAsync("https://api.razorpay.com/v1/orders", content);
                var body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine("RAZORPAY ORDER ERROR: " + body);
                    return StatusCode((int)response.StatusCode, new
                    {
                        success = false,
                        message = "Unable to create Razorpay order. Verify your Razorpay Test API keys."
                    });
                }

                using var doc = JsonDocument.Parse(body);
                var razorpayOrderId = doc.RootElement.GetProperty("id").GetString();

                return Json(new
                {
                    success = true,
                    orderId = razorpayOrderId,
                    amount = amountInPaise,
                    currency = "INR",
                    keyId = _razorpaySettings.KeyId
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine("RAZORPAY CREATE ORDER EXCEPTION: " + ex);
                return StatusCode(500, new { success = false, message = "Error connecting to Razorpay." });
            }
        }

        [HttpPost]
        [ActionName("summary")]
        public async Task<IActionResult> summaryPost(
            string stripeToken,
            string razorpay_payment_id,
            string razorpay_order_id,
            string razorpay_signature,
            string paymentProvider)
        {
            var claimIdentity = (ClaimsIdentity)User.Identity;
            var claims = claimIdentity.FindFirst(ClaimTypes.NameIdentifier);

            if (claims == null)
                return NotFound();

            if (shoppingCartVM == null)
                return RedirectToAction(nameof(Index));

            var ids = shoppingCartVM.SelectedCartIds;

            if (ids == null || !ids.Any())
                return RedirectToAction(nameof(Index));

            // GET CART ITEMS
            shoppingCartVM.ListCart = _unitOfWork.ShoppingCart
                .GetAll(
                    sc => sc.ApplicationUserId == claims.Value &&
                          ids.Contains(sc.Id),
                    includeProperties: "Product"
                ).ToList();

            if (!shoppingCartVM.ListCart.Any())
            {
                TempData["error"] = "Your selected cart items could not be found.";
                return RedirectToAction(nameof(Index));
            }

            // GET CUSTOMER
            shoppingCartVM.OrderHeader.ApplicationUser =
                _unitOfWork.ApplicationUser.FirstOrDefault(
                    au => au.Id == claims.Value
                );

            if (shoppingCartVM.OrderHeader.ApplicationUser == null)
                return NotFound();

            // GET LOGGED-IN CUSTOMER EMAIL (Generic across local & external accounts)
            var customer = await _userManager.GetUserAsync(User);
            string customerEmail = customer?.Email
                ?? shoppingCartVM.OrderHeader.ApplicationUser?.Email
                ?? User.FindFirstValue(ClaimTypes.Email);

            if (string.IsNullOrWhiteSpace(customerEmail))
            {
                Console.WriteLine("WARNING: Logged-in account has no email address configured.");
            }

            // INITIAL ORDER INFORMATION
            shoppingCartVM.OrderHeader.OrderStatus = SD.OrderStatusPending;
            shoppingCartVM.OrderHeader.PaymentStatus = SD.PaymentStatusPending;
            shoppingCartVM.OrderHeader.Orderdate = DateTime.Now;
            shoppingCartVM.OrderHeader.ApplicationUserId = claims.Value;

            // CREATE ORDER HEADER
            _unitOfWork.OrderHeader.Add(shoppingCartVM.OrderHeader);
            _unitOfWork.Save();

            bool isCompanyUser = User.IsInRole(SD.Role_Company);
            // CREATE ORDER DETAILS
            foreach (var list in shoppingCartVM.ListCart)
            {
                list.Price = SD.GetPriceForUser(
                    isCompanyUser,
                    list.Count,
                    list.Product.Price,
                    list.Product.Price50,
                    list.Product.Price100
                );

                shoppingCartVM.OrderHeader.OrderTotal += list.Price * list.Count;

                OrderDetail orderDetail = new OrderDetail
                {
                    OrderHeaderId = shoppingCartVM.OrderHeader.Id,
                    ProductId = list.ProductId,
                    Price = list.Price,
                    Count = list.Count
                };

                _unitOfWork.OrderDetail.Add(orderDetail);
            }

            _unitOfWork.Save();

            // REMOVE SELECTED ITEMS FROM CART
            _unitOfWork.ShoppingCart.RemoveRange(shoppingCartVM.ListCart);
            _unitOfWork.Save();

            // UPDATE CART COUNT
            HttpContext.Session.SetInt32(
                SD.Ss_CartSessionCount,
                _unitOfWork.ShoppingCart
                    .GetAll(sc => sc.ApplicationUserId == claims.Value)
                    .Count()
            );

            // RAZORPAY TEST PAYMENT
            if (string.Equals(paymentProvider, "Razorpay", StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrWhiteSpace(razorpay_payment_id) &&
                    !string.IsNullOrWhiteSpace(razorpay_order_id) &&
                    !string.IsNullOrWhiteSpace(razorpay_signature) &&
                    VerifyRazorpaySignature(razorpay_order_id, razorpay_payment_id, razorpay_signature))
                {
                    shoppingCartVM.OrderHeader.TransactionId = razorpay_payment_id;
                    shoppingCartVM.OrderHeader.OrderStatus = SD.OrderStatusApproved;
                    shoppingCartVM.OrderHeader.PaymentStatus = SD.PaymentStatusApproved;
                    shoppingCartVM.OrderHeader.Orderdate = DateTime.Now;

                    _unitOfWork.Save();
                    await NotifyOrderSuccessAsync(shoppingCartVM.OrderHeader, customerEmail, shoppingCartVM.ListCart);
                }
                else
                {
                    shoppingCartVM.OrderHeader.PaymentStatus = SD.PaymentStatusRejected;
                    _unitOfWork.Save();
                    TempData["error"] = "Razorpay payment verification failed.";
                }

                return RedirectToAction(
                    nameof(OrderConfirmation),
                    new { id = shoppingCartVM.OrderHeader.Id }
                );
            }

            // PAY LATER
            if (string.IsNullOrEmpty(stripeToken))
            {
                shoppingCartVM.OrderHeader.PaymentStatus = SD.PaymentStatusDelayPayment;
                shoppingCartVM.OrderHeader.PaymentDueDate = DateTime.Now.AddDays(30);
                shoppingCartVM.OrderHeader.OrderStatus = SD.OrderStatusApproved;

                _unitOfWork.Save();

                // SEND ORDER CONFIRMATION EMAIL
                await SendOrderConfirmationEmailAsync(
                    customerEmail,
                    shoppingCartVM.OrderHeader,
                    shoppingCartVM.ListCart
                );

                return RedirectToAction(
                    nameof(OrderConfirmation),
                    new { id = shoppingCartVM.OrderHeader.Id }
                );
            }

            // STRIPE PAYMENT
            try
            {
                long amountInCents = Convert.ToInt64(
                    Math.Round(
                        shoppingCartVM.OrderHeader.OrderTotal * 100,
                        MidpointRounding.AwayFromZero
                    )
                );

                // CREATE PAYMENT METHOD
                var paymentMethodService = new PaymentMethodService();

                var paymentMethod = paymentMethodService.Create(
                    new PaymentMethodCreateOptions
                    {
                        Type = "card",
                        Card = new PaymentMethodCardOptions
                        {
                            Token = stripeToken
                        }
                    }
                );

                // CREATE PAYMENT INTENT
                var paymentIntentService = new PaymentIntentService();

                var paymentIntent = paymentIntentService.Create(
                    new PaymentIntentCreateOptions
                    {
                        Amount = amountInCents,
                        Currency = string.IsNullOrWhiteSpace(_stripeSettings?.Currency) ? "inr" : _stripeSettings.Currency,
                        PaymentMethod = paymentMethod.Id,
                        Confirm = true,
                        AutomaticPaymentMethods =
                            new PaymentIntentAutomaticPaymentMethodsOptions
                            {
                                Enabled = true,
                                AllowRedirects = "never"
                            },
                        Description = "Order Id: " + shoppingCartVM.OrderHeader.Id
                    }
                );

                // PAYMENT SUCCESS
                if (paymentIntent.Status == "succeeded")
                {
                    shoppingCartVM.OrderHeader.TransactionId = paymentIntent.Id;
                    shoppingCartVM.OrderHeader.OrderStatus = SD.OrderStatusApproved;
                    shoppingCartVM.OrderHeader.PaymentStatus = SD.PaymentStatusApproved;
                    shoppingCartVM.OrderHeader.Orderdate = DateTime.Now;

                    _unitOfWork.Save();
                    await NotifyOrderSuccessAsync(shoppingCartVM.OrderHeader, customerEmail, shoppingCartVM.ListCart);
                }
                else
                {
                    // PAYMENT FAILED
                    shoppingCartVM.OrderHeader.PaymentStatus = SD.PaymentStatusRejected;

                    _unitOfWork.Save();

                    TempData["error"] = "Payment was not successful.";
                }
            }
            catch (StripeException ex)
            {
                // STRIPE ERROR
                shoppingCartVM.OrderHeader.PaymentStatus = SD.PaymentStatusRejected;

                _unitOfWork.Save();

                Console.WriteLine("STRIPE ERROR:");
                Console.WriteLine(ex.ToString());

                TempData["error"] = "Payment failed. Please try again.";

                return RedirectToAction(
                    nameof(OrderConfirmation),
                    new { id = shoppingCartVM.OrderHeader.Id }
                );
            }
            catch (Exception ex)
            {
                // GENERAL ERROR
                shoppingCartVM.OrderHeader.PaymentStatus = SD.PaymentStatusRejected;

                _unitOfWork.Save();

                Console.WriteLine("GENERAL PAYMENT ERROR:");
                Console.WriteLine(ex.ToString());

                TempData["error"] =
                    "Something went wrong while processing your order.";

                return RedirectToAction(
                    nameof(OrderConfirmation),
                    new { id = shoppingCartVM.OrderHeader.Id }
                );
            }

            // ORDER CONFIRMATION
            return RedirectToAction(
                nameof(OrderConfirmation),
                new { id = shoppingCartVM.OrderHeader.Id }
            );
        }

        private bool VerifyRazorpaySignature(string orderId, string paymentId, string signature)
        {
            if (string.IsNullOrWhiteSpace(_razorpaySettings?.KeySecret))
                return false;

            var payload = $"{orderId}|{paymentId}";
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_razorpaySettings.KeySecret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
            var generatedSignature = Convert.ToHexString(hash).ToLowerInvariant();
            var providedBytes = Encoding.UTF8.GetBytes(signature.Trim().ToLowerInvariant());
            var generatedBytes = Encoding.UTF8.GetBytes(generatedSignature);

            return providedBytes.Length == generatedBytes.Length &&
                   CryptographicOperations.FixedTimeEquals(generatedBytes, providedBytes);
        }

        private async Task NotifyOrderSuccessAsync(
            OrderHeader orderHeader,
            string customerEmail,
            IEnumerable<ShoppingCart> cartItems = null)
        {
            var phone = orderHeader.PhoneNumber;
            var name = orderHeader.Name;
            var orderId = orderHeader.Id;
            var orderTotal = orderHeader.OrderTotal;

            if (!string.IsNullOrWhiteSpace(phone))
            {
                Console.WriteLine("ORDER PAYMENT SUCCESS");
                Console.WriteLine($"Order ID: {orderId}");
                Console.WriteLine($"Customer: {name}");
                Console.WriteLine($"Phone: {phone}");
                Console.WriteLine($"Order Total: {orderTotal}");

                try
                {
                    Console.WriteLine("Sending Twilio SMS...");
                    await _twilioService.SendOrderSmsAsync(phone, name, orderId, orderTotal);
                    Console.WriteLine("SMS SENT SUCCESSFULLY.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine("TWILIO SMS ERROR");
                    Console.WriteLine(ex.ToString());
                }

                try
                {
                    Console.WriteLine("Making Twilio phone call...");
                    await _twilioService.MakeOrderCallAsync(phone, name, orderId);
                    Console.WriteLine("CALL CREATED SUCCESSFULLY.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine("TWILIO CALL ERROR");
                    Console.WriteLine(ex.ToString());
                }

                Console.WriteLine("TWILIO PROCESS FINISHED");
            }
            else
            {
                Console.WriteLine("TWILIO SKIPPED: Customer phone number is empty.");
                TempData["TwilioError"] = "Order successful, but customer phone number is missing.";
            }

            await SendOrderConfirmationEmailAsync(customerEmail, orderHeader, cartItems);
        }


        // SUMMARY - POST / PAYMENT
        //[HttpPost]
        //[ActionName("summary")]
        //public async Task<IActionResult> summaryPost(
        //    string stripeToken)
        //{
        //    var claimIdentity = (ClaimsIdentity)User.Identity;
        //    var claims = claimIdentity.FindFirst(
        //        ClaimTypes.NameIdentifier
        //    );
        //    if (claims == null)
        //        return NotFound();
        //    if (shoppingCartVM == null)
        //        return RedirectToAction(nameof(Index));
        //    var ids = shoppingCartVM.SelectedCartIds;
        //    if (ids == null || !ids.Any())
        //        return RedirectToAction(nameof(Index));
        //    // GET CART ITEMS
        //    shoppingCartVM.ListCart =
        //        _unitOfWork.ShoppingCart
        //            .GetAll(
        //                sc =>
        //                    sc.ApplicationUserId == claims.Value &&
        //                    ids.Contains(sc.Id),
        //                includeProperties: "Product"
        //            )
        //            .ToList();
        //    if (!shoppingCartVM.ListCart.Any())
        //    {
        //        TempData["error"] =
        //            "Your selected cart items could not be found.";
        //        return RedirectToAction(nameof(Index));
        //    }
        //    // GET CUSTOMER
        //    shoppingCartVM.OrderHeader.ApplicationUser =
        //        _unitOfWork.ApplicationUser.FirstOrDefault(
        //            au => au.Id == claims.Value
        //        );
        //    if (shoppingCartVM.OrderHeader.ApplicationUser == null)
        //        return NotFound();
        //    // INITIAL ORDER INFORMATION
        //    shoppingCartVM.OrderHeader.OrderStatus =
        //        SD.OrderStatusPending;
        //    shoppingCartVM.OrderHeader.PaymentStatus =
        //        SD.PaymentStatusPending;
        //    shoppingCartVM.OrderHeader.Orderdate =
        //        DateTime.Now;
        //    shoppingCartVM.OrderHeader.ApplicationUserId =
        //        claims.Value;
        //    // CREATE ORDER HEADER
        //    _unitOfWork.OrderHeader.Add(
        //        shoppingCartVM.OrderHeader
        //    );
        //    _unitOfWork.Save();
        //    // CREATE ORDER DETAILS
        //    foreach (var list in shoppingCartVM.ListCart)
        //    {
        //        list.Price = SD.GetPriceBasedOnQuantity(
        //            list.Count,
        //            list.Product.Price,
        //            list.Product.Price50,
        //            list.Product.Price100
        //        );
        //        shoppingCartVM.OrderHeader.OrderTotal +=
        //            list.Price * list.Count;
        //        OrderDetail orderDetail = new OrderDetail
        //        {
        //            OrderHeaderId =
        //                shoppingCartVM.OrderHeader.Id,
        //            ProductId =
        //                list.ProductId,
        //            Price =
        //                list.Price,
        //            Count =
        //                list.Count
        //        };
        //        _unitOfWork.OrderDetail.Add(orderDetail);
        //    }
        //    _unitOfWork.Save();
        //    // REMOVE SELECTED ITEMS FROM CART
        //    _unitOfWork.ShoppingCart.RemoveRange(
        //        shoppingCartVM.ListCart
        //    );
        //    _unitOfWork.Save();
        //    // UPDATE CART COUNT
        //    HttpContext.Session.SetInt32(
        //        SD.Ss_CartSessionCount,
        //        _unitOfWork.ShoppingCart
        //            .GetAll(
        //                sc =>
        //                    sc.ApplicationUserId == claims.Value
        //            )
        //            .Count()
        //    );
        //    // PAY LATER
        //    if (string.IsNullOrEmpty(stripeToken))
        //    {
        //        shoppingCartVM.OrderHeader.PaymentStatus =
        //            SD.PaymentStatusDelayPayment;
        //        shoppingCartVM.OrderHeader.PaymentDueDate =
        //            DateTime.Now.AddDays(30);
        //        shoppingCartVM.OrderHeader.OrderStatus =
        //            SD.OrderStatusApproved;
        //        _unitOfWork.Save();
        //        return RedirectToAction(
        //            nameof(OrderConfirmation),
        //            new
        //            {
        //                id = shoppingCartVM.OrderHeader.Id
        //            }
        //        );
        //    }
        //    // STRIPE PAYMENT
        //    try
        //    {
        //        long amountInCents =
        //            Convert.ToInt64(
        //                Math.Round(
        //                    shoppingCartVM.OrderHeader.OrderTotal * 100,
        //                    MidpointRounding.AwayFromZero
        //                )
        //            );
        //        // CREATE PAYMENT METHOD
        //        var paymentMethodService =
        //            new PaymentMethodService();
        //        var paymentMethod =
        //            paymentMethodService.Create(
        //                new PaymentMethodCreateOptions
        //                {
        //                    Type = "card",
        //                    Card =
        //                        new PaymentMethodCardOptions
        //                        {
        //                            Token = stripeToken
        //                        }
        //                }
        //            );
        //        // CREATE PAYMENT INTENT
        //        var paymentIntentService =
        //            new PaymentIntentService();
        //        var paymentIntent =
        //            paymentIntentService.Create(
        //                new PaymentIntentCreateOptions
        //                {
        //                    Amount = amountInCents,
        //                    Currency = "usd",
        //                    PaymentMethod =
        //                        paymentMethod.Id,
        //                    Confirm = true,
        //                    AutomaticPaymentMethods =
        //                        new PaymentIntentAutomaticPaymentMethodsOptions
        //                        {
        //                            Enabled = true,
        //                            AllowRedirects = "never"
        //                        },
        //                    Description =
        //                        "Order Id: " +
        //                        shoppingCartVM.OrderHeader.Id
        //                }
        //            );
        //        // PAYMENT SUCCESS
        //        if (paymentIntent.Status == "succeeded")
        //        {
        //            // ------------------------------------------------
        //            // UPDATE ORDER
        //            // ------------------------------------------------
        //            shoppingCartVM.OrderHeader.TransactionId =
        //                paymentIntent.Id;
        //            shoppingCartVM.OrderHeader.OrderStatus =
        //                SD.OrderStatusApproved;
        //            shoppingCartVM.OrderHeader.PaymentStatus =
        //                SD.PaymentStatusApproved;
        //            shoppingCartVM.OrderHeader.Orderdate =
        //                DateTime.Now;
        //            _unitOfWork.Save();
        //            // ------------------------------------------------
        //            // GET CUSTOMER INFORMATION
        //            // ------------------------------------------------
        //            var phone =
        //                shoppingCartVM.OrderHeader.PhoneNumber;
        //            var name =
        //                shoppingCartVM.OrderHeader.Name;
        //            var orderId =
        //                shoppingCartVM.OrderHeader.Id;
        //            var orderTotal =
        //                shoppingCartVM.OrderHeader.OrderTotal;
        //            // TWILIO NOTIFICATION
        //            if (!string.IsNullOrWhiteSpace(phone))
        //            {
        //                Console.WriteLine(
        //                    "======================================"
        //                );
        //                Console.WriteLine(
        //                    "ORDER PAYMENT SUCCESS"
        //                );
        //                Console.WriteLine(
        //                    $"Order ID: {orderId}"
        //                );
        //                Console.WriteLine(
        //                    $"Customer: {name}"
        //                );
        //                Console.WriteLine(
        //                    $"Phone: {phone}"
        //                );
        //                Console.WriteLine(
        //                    $"Order Total: {orderTotal}"
        //                );
        //                Console.WriteLine(
        //                    "======================================"
        //                );
        //                // SMS
        //                try
        //                {
        //                    Console.WriteLine(
        //                        "Sending Twilio SMS..."
        //                    );
        //                    await _twilioService
        //                        .SendOrderSmsAsync(
        //                            phone,
        //                            name,
        //                            orderId,
        //                            orderTotal
        //                        );
        //                    Console.WriteLine(
        //                        "SMS SENT SUCCESSFULLY."
        //                    );
        //                }
        //                catch (Exception ex)
        //                {
        //                    Console.WriteLine(
        //                        "======================================"
        //                    );
        //                    Console.WriteLine(
        //                        "TWILIO SMS ERROR"
        //                    );
        //                    Console.WriteLine(
        //                        ex.ToString()
        //                    );
        //                    Console.WriteLine(
        //                        "======================================"
        //                    );
        //                }
        //                // PHONE CALL
        //                try
        //                {
        //                    Console.WriteLine(
        //                        "Making Twilio phone call..."
        //                    );
        //                    await _twilioService
        //                        .MakeOrderCallAsync(
        //                            phone,
        //                            name,
        //                            orderId
        //                        );
        //                    Console.WriteLine(
        //                        "CALL CREATED SUCCESSFULLY."
        //                    );
        //                }
        //                catch (Exception ex)
        //                {
        //                    Console.WriteLine(
        //                        "======================================"
        //                    );
        //                    Console.WriteLine(
        //                        "TWILIO CALL ERROR"
        //                    );
        //                    Console.WriteLine(
        //                        ex.ToString()
        //                    );
        //                    Console.WriteLine(
        //                        "======================================"
        //                    );
        //                }
        //                Console.WriteLine(
        //                    "======================================"
        //                );
        //                Console.WriteLine(
        //                    "TWILIO PROCESS FINISHED"
        //                );
        //                Console.WriteLine(
        //                    "======================================"
        //                );
        //            }
        //            else
        //            {
        //                Console.WriteLine(
        //                    "======================================"
        //                );
        //                Console.WriteLine(
        //                    "TWILIO SKIPPED"
        //                );
        //                Console.WriteLine(
        //                    "Customer phone number is empty."
        //                );
        //                Console.WriteLine(
        //                    "======================================"
        //                );
        //                TempData["TwilioError"] =
        //                    "Order successful, but customer phone number is missing.";
        //            }
        //        }
        //        else
        //        {
        //            // PAYMENT FAILED
        //            shoppingCartVM.OrderHeader.PaymentStatus =
        //                SD.PaymentStatusRejected;
        //            _unitOfWork.Save();
        //            TempData["error"] =
        //                "Payment was not successful.";
        //        }
        //    }
        //    catch (StripeException ex)
        //    {
        //        // STRIPE ERROR
        //        shoppingCartVM.OrderHeader.PaymentStatus =
        //            SD.PaymentStatusRejected;
        //        _unitOfWork.Save();
        //        Console.WriteLine(
        //            "STRIPE ERROR:"
        //        );
        //        Console.WriteLine(
        //            ex.ToString()
        //        );
        //        TempData["error"] =
        //            "Payment failed. Please try again.";
        //        return RedirectToAction(
        //            nameof(OrderConfirmation),
        //            new
        //            {
        //                id =
        //                    shoppingCartVM.OrderHeader.Id
        //            }
        //        );
        //    }
        //    catch (Exception ex)
        //    {
        //        // GENERAL ERROR
        //        shoppingCartVM.OrderHeader.PaymentStatus =
        //            SD.PaymentStatusRejected;
        //        _unitOfWork.Save();
        //        Console.WriteLine(
        //            "GENERAL PAYMENT ERROR:"
        //        );
        //        Console.WriteLine(
        //            ex.ToString()
        //        );
        //        TempData["error"] =
        //            "Something went wrong while processing your order.";
        //        return RedirectToAction(
        //            nameof(OrderConfirmation),
        //            new
        //            {
        //                id =
        //                    shoppingCartVM.OrderHeader.Id
        //            }
        //        );
        //    }
        //    // ORDER CONFIRMATION
        //    return RedirectToAction(
        //        nameof(OrderConfirmation),
        //        new
        //        {
        //            id =
        //                shoppingCartVM.OrderHeader.Id
        //        }
        //    );
        //}


        private async Task SendOrderConfirmationEmailAsync(
            string customerEmail,
            OrderHeader order,
            IEnumerable<ShoppingCart> cartItems = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(customerEmail))
                {
                    Console.WriteLine("ORDER EMAIL SKIPPED: Recipient email is empty.");
                    return;
                }

                var lineItems = cartItems != null && cartItems.Any()
                    ? cartItems.Select(c => new OrderEmailLineItem
                    {
                        Title = c.Product?.Title ?? "Book",
                        Author = c.Product?.Author ?? "",
                        Quantity = c.Count,
                        UnitPrice = c.Price
                    }).ToList()
                    : _unitOfWork.OrderDetail
                        .GetAll(od => od.OrderHeaderId == order.Id, includeProperties: "Product")
                        .Select(od => new OrderEmailLineItem
                        {
                            Title = od.Product?.Title ?? "Book",
                            Author = od.Product?.Author ?? "",
                            Quantity = od.Count,
                            UnitPrice = od.Price
                        }).ToList();

                var emailData = new OrderEmailData
                {
                    OrderId = order.Id,
                    CustomerName = order.Name,
                    CustomerEmail = customerEmail,
                    OrderDate = order.Orderdate,
                    OrderTotal = order.OrderTotal,
                    OrderStatus = order.OrderStatus,
                    PaymentStatus = order.PaymentStatus,
                    TransactionId = order.TransactionId,
                    PhoneNumber = order.PhoneNumber,
                    DeliveryAddress = $"{order.StreetAddress}, {order.City}, {order.State} - {order.PostalCode}",
                    Items = lineItems
                };

                string emailMessage = OrderEmailBuilder.BuildOrderConfirmationHtml(emailData);

                await _emailSender.SendEmailAsync(
                    customerEmail,
                    $"Order Confirmation - Order #{order.Id}",
                    emailMessage
                );
                Console.WriteLine("EMAIL RECIPIENT: " + customerEmail);
                Console.WriteLine("Order confirmation email sent successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine("ORDER EMAIL ERROR:");
                Console.WriteLine(ex.ToString());

                TempData["EmailError"] =
                    "Your order was successful, but confirmation email could not be sent.";
            }
        }


        // ORDER CONFIRMATION
        public IActionResult OrderConfirmation(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var orderHeader = _unitOfWork.OrderHeader.FirstOrDefault(
                oh => oh.Id == id,
                includeProperties: "ApplicationUser"
            );

            if (orderHeader == null)
            {
                return NotFound();
            }

            if (orderHeader.ApplicationUserId != userId &&
                !User.IsInRole(SD.Role_Admin) &&
                !User.IsInRole(SD.Role_Employee))
            {
                return Forbid();
            }

            var orderDetails = orderHeader != null
                ? _unitOfWork.OrderDetail.GetAll(
                    od => od.OrderHeaderId == id,
                    includeProperties: "Product,Product.CoverType"
                ).ToList()
                : new List<OrderDetail>();

            var vm = new OrderConfirmationVM
            {
                OrderId = id,
                OrderHeader = orderHeader,
                OrderDetails = orderDetails
            };

            return View(vm);
        }



        // DELETE CART ITEM
        #region APIs

        public IActionResult delete(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new { success = false, message = "Please sign in first." });

            var cart = _unitOfWork.ShoppingCart.FirstOrDefault(
                sc => sc.Id == id && sc.ApplicationUserId == userId);
            if (cart == null)
            {
                return Json(
                    new
                    {
                        success = false,
                        message = "Cart item not found."
                    }
                );
            }
            _unitOfWork.ShoppingCart.Remove(cart);
            _unitOfWork.Save();
            var count = _unitOfWork.ShoppingCart
                .GetAll(sc => sc.ApplicationUserId == userId)
                .Count();
            HttpContext.Session.SetInt32(SD.Ss_CartSessionCount, count);
            return Json(
                new
                {
                    success = true,
                    message = "Item deleted from cart!"
                }
            );
        }

        #endregion
    }
}
