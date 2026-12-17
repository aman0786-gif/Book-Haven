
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

builder.Services.ConfigureExternalCookie(options =>
{
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.IsEssential = true;
});

// Authentication (register each OAuth provider only when valid credentials are configured)
static void ConfigureExternalOAuth(Microsoft.AspNetCore.Authentication.OAuth.OAuthOptions options)
{
    options.CorrelationCookie.SameSite = SameSiteMode.Lax;
    options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.CorrelationCookie.IsEssential = true;
    options.Events.OnRemoteFailure = context =>
    {
        var message = context.Failure?.Message ?? "External login could not be completed. Please try again.";
        context.Response.Redirect("/Identity/Account/Login?remoteError=" + Uri.EscapeDataString(message));
        context.HandleResponse();
        return Task.CompletedTask;
    };
}

var authBuilder = builder.Services.AddAuthentication();

var facebookAppId = builder.Configuration["Authentication:Facebook:AppId"]?.Trim();
var facebookAppSecret = builder.Configuration["Authentication:Facebook:AppSecret"]?.Trim();
if (!string.IsNullOrWhiteSpace(facebookAppId) && !string.IsNullOrWhiteSpace(facebookAppSecret))
{
    authBuilder.AddFacebook(options =>
    {
        options.AppId = facebookAppId;
        options.AppSecret = facebookAppSecret;
        ConfigureExternalOAuth(options);
    });
}

var googleClientId = builder.Configuration["Authentication:Google:ClientId"]?.Trim();
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"]?.Trim();
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    authBuilder.AddGoogle(options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
        ConfigureExternalOAuth(options);
    });
}

var twitterClientId = builder.Configuration["Authentication:Twitter:ClientId"]?.Trim();
var twitterClientSecret = builder.Configuration["Authentication:Twitter:ClientSecret"]?.Trim();
if (!string.IsNullOrWhiteSpace(twitterClientId) && !string.IsNullOrWhiteSpace(twitterClientSecret))
{
    authBuilder.AddTwitter(options =>
    {
        options.ClientId = twitterClientId;
        options.ClientSecret = twitterClientSecret;
        ConfigureExternalOAuth(options);
    });
}

var githubClientId = builder.Configuration["Authentication:GitHub:ClientId"]?.Trim();
var githubClientSecret = builder.Configuration["Authentication:GitHub:ClientSecret"]?.Trim();
if (!string.IsNullOrWhiteSpace(githubClientId) && !string.IsNullOrWhiteSpace(githubClientSecret))
{
    authBuilder.AddGitHub(options =>
    {
        options.ClientId = githubClientId;
        options.ClientSecret = githubClientSecret;
        options.Scope.Add("user:email");
        ConfigureExternalOAuth(options);
    });
}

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

    if (!string.IsNullOrWhiteSpace(adminEmail))
    {
        if (!await roleManager.RoleExistsAsync(SD.Role_Admin))
        {
            await roleManager.CreateAsync(new IdentityRole(SD.Role_Admin));
        }

        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser != null &&
            !await userManager.IsInRoleAsync(adminUser, SD.Role_Admin))
        {
            await userManager.AddToRoleAsync(adminUser, SD.Role_Admin);
        }
    }
}

// Forwarded Headers (preserve HTTPS scheme behind IIS / reverse proxy for OAuth callbacks)
var forwardedHeadersOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto
};
forwardedHeadersOptions.KnownIPNetworks.Clear();
forwardedHeadersOptions.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeadersOptions);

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

// In Development, automatically fetch & cache product images uploaded on the live site if missing locally
if (app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        var path = context.Request.Path.Value;
        if (!string.IsNullOrEmpty(path) &&
            path.StartsWith("/images/products/", StringComparison.OrdinalIgnoreCase))
        {
            var fileName = Path.GetFileName(path);
            if (!string.IsNullOrWhiteSpace(fileName))
            {
                var webRoot = app.Environment.WebRootPath
                    ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
                var localDir = Path.Combine(webRoot, "images", "products");
                var localFile = Path.Combine(localDir, fileName);

                if (!System.IO.File.Exists(localFile))
                {
                    try
                    {
                        var httpFactory = context.RequestServices.GetRequiredService<IHttpClientFactory>();
                        using var client = httpFactory.CreateClient();
                        client.Timeout = TimeSpan.FromSeconds(5);
                        using var resp = await client.GetAsync($"https://bookhaven.tryasp.net/images/products/{Uri.EscapeDataString(fileName)}");
                        if (resp.IsSuccessStatusCode)
                        {
                            var bytes = await resp.Content.ReadAsByteArrayAsync();
                            Directory.CreateDirectory(localDir);
                            await System.IO.File.WriteAllBytesAsync(localFile, bytes);
                        }
                    }
                    catch
                    {
                        // Ignore remote fallback failures during offline development
                    }
                }
            }
        }

        await next();
    });
}

// Static Files (serve WebRootPath + ContentRootPath/wwwroot + ContentRootPath to prevent IIS path mismatches)
var staticProviders = new List<IFileProvider>();

if (app.Environment.WebRootFileProvider != null)
{
    staticProviders.Add(app.Environment.WebRootFileProvider);
}

var candidateRoots = new[]
{
    app.Environment.WebRootPath,
    Path.Combine(app.Environment.ContentRootPath, "wwwroot"),
    app.Environment.ContentRootPath
};

foreach (var root in candidateRoots
    .Where(p => !string.IsNullOrWhiteSpace(p))
    .Distinct(StringComparer.OrdinalIgnoreCase))
{
    try
    {
        Directory.CreateDirectory(root);
        staticProviders.Add(new PhysicalFileProvider(root));
    }
    catch
    {
        // Skip non-writable candidate root if host restricts access
    }
}

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = staticProviders.Count == 1
        ? staticProviders[0]
        : new CompositeFileProvider(staticProviders)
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
