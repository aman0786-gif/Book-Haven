
using Ecommerce_Book_Project.DataAccess.Data;
using Ecommerce_Book_Project.DataAccess.Repository;
using Ecommerce_Book_Project.DataAccess.Repository.IRepository;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Ecommerce_Book_Project.Models;
using Microsoft.AspNetCore.Identity.UI.Services;
using Ecommerce_Book_Project.Services;
using Ecommerce_Book_Project.Utility;
using Stripe;
using Ecommerce_Book_Project.Utilities;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// Database Configuration
var cs = builder.Configuration.GetConnectionString("conStr")
    ?? throw new InvalidOperationException("Connection string 'conStr' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(cs));

// Identity Configuration
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddDefaultTokenProviders()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// MVC Configuration
var mvcBuilder = builder.Services.AddControllersWithViews();

if (builder.Environment.IsDevelopment())
{
    mvcBuilder.AddRazorRuntimeCompilation();
}

builder.Services.AddRazorPages();

// Data Protection Configuration
var dataProtectionKeysDir = Path.Combine(
    builder.Environment.ContentRootPath,
    "App_Data",
    "DataProtection-Keys"
);

Directory.CreateDirectory(dataProtectionKeysDir);

builder.Services.AddDataProtection()
    .SetApplicationName("BookHaven")
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysDir));

// Dependency Injection
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IEmailSender, EmailSender>();
builder.Services.AddScoped<ITwilioService, TwilioService>();
builder.Services.AddScoped<OrderRefundService>();

// Cookie Configuration
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
    options.LogoutPath = "/Identity/Account/Logout";
});

// Authentication
builder.Services.AddAuthentication();

// Session Configuration
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddHttpClient();

// Payment and Service Settings
builder.Services.Configure<StripeSettings>(
    builder.Configuration.GetSection("StripeSettings"));

builder.Services.Configure<RazorpaySettings>(
    builder.Configuration.GetSection("RazorpaySettings"));

builder.Services.Configure<TwilioSettings>(
    builder.Configuration.GetSection("Twilio"));

builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));

// Build Application
var app = builder.Build();

// Seed Admin Role
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

    string adminEmail = app.Configuration["AdminSettings:Email"] ?? "";

    if (!await roleManager.RoleExistsAsync("Admin"))
    {
        await roleManager.CreateAsync(new IdentityRole("Admin"));
    }

    var adminUser = await userManager.FindByEmailAsync(adminEmail);

    if (adminUser != null &&
        !await userManager.IsInRoleAsync(adminUser, "Admin"))
    {
        await userManager.AddToRoleAsync(adminUser, "Admin");
    }
}

// Forwarded Headers
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto
});

// Error Handling
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// HTTPS
app.UseHttpsRedirection();

// Explicit Static Files Directory
var uploadsRoot = Path.Combine(
    app.Environment.ContentRootPath,
    "wwwroot"
);

Directory.CreateDirectory(uploadsRoot);

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsRoot)
});

// Session
app.UseSession();

// Routing
app.UseRouting();

// Authentication
app.UseAuthentication();

// Stripe Configuration
var stripeSecretKey =
    builder.Configuration.GetSection("StripeSettings")["SecretKey"];

if (!string.IsNullOrWhiteSpace(stripeSecretKey))
{
    StripeConfiguration.ApiKey = stripeSecretKey;
}

// Authorization
app.UseAuthorization();

// Static Assets
app.MapStaticAssets();

// Default Route
app.MapControllerRoute(
    name: "default",
    pattern: "{area=Customer}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Razor Pages
app.MapRazorPages()
    .WithStaticAssets();

// Run Application
app.Run();
