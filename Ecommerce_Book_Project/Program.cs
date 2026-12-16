
using Ecommerce_Book_Project.DataAccess.Data;
using Ecommerce_Book_Project.DataAccess.Repository;
using Ecommerce_Book_Project.DataAccess.Repository.IRepository;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Ecommerce_Book_Project.Models;
using Microsoft.AspNetCore.Identity.UI.Services;
using Ecommerce_Book_Project.Services;
using Ecommerce_Book_Project.Utility;
using Stripe;
using Ecommerce_Book_Project.Utilities;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var cs = builder.Configuration.GetConnectionString("conStr") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(cs));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentity<ApplicationUser, IdentityRole>().
    AddDefaultTokenProviders().
    AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddControllersWithViews().AddRazorRuntimeCompilation();
builder.Services.AddRazorPages();

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IEmailSender, EmailSender>();
builder.Services.AddScoped<ITwilioService, TwilioService>();
builder.Services.AddScoped<OrderRefundService>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = $"/Identity/Account/Login";
    options.AccessDeniedPath = $"/Identity/Account/AccessDenied";
    options.LogoutPath = $"/Identity/Account/Logout";
});

// Authentication
var authBuilder = builder.Services.AddAuthentication();


// Facebook
var facebookId = builder.Configuration["Authentication:Facebook:AppId"];
var facebookSecret = builder.Configuration["Authentication:Facebook:AppSecret"];

if (!string.IsNullOrWhiteSpace(facebookId) &&
    !string.IsNullOrWhiteSpace(facebookSecret))
{
    authBuilder.AddFacebook(options =>
    {
        options.AppId = facebookId;
        options.AppSecret = facebookSecret;
    });
}
Console.WriteLine("=== OAuth Configuration Check ===");
Console.WriteLine($"Facebook: ID={(!string.IsNullOrWhiteSpace(facebookId))}, Secret={(!string.IsNullOrWhiteSpace(facebookSecret))}");

// Google
var googleId = builder.Configuration["Authentication:Google:ClientId"];
var googleSecret = builder.Configuration["Authentication:Google:ClientSecret"];

if (!string.IsNullOrWhiteSpace(googleId) &&
    !string.IsNullOrWhiteSpace(googleSecret))
{
    authBuilder.AddGoogle(options =>
    {
        options.ClientId = googleId;
        options.ClientSecret = googleSecret;
    });
}
Console.WriteLine($"Google: ID={(!string.IsNullOrWhiteSpace(googleId))}, Secret={(!string.IsNullOrWhiteSpace(googleSecret))}");
// Twitter
var twitterId = builder.Configuration["Authentication:Twitter:ClientId"];
var twitterSecret = builder.Configuration["Authentication:Twitter:ClientSecret"];

if (!string.IsNullOrWhiteSpace(twitterId) &&
    !string.IsNullOrWhiteSpace(twitterSecret))
{
    authBuilder.AddTwitter(options =>
    {
        options.ClientId = twitterId;
        options.ClientSecret = twitterSecret;
    });
}
Console.WriteLine($"Twitter: ID={(!string.IsNullOrWhiteSpace(twitterId))}, Secret={(!string.IsNullOrWhiteSpace(twitterSecret))}");

// GitHub
var githubId = builder.Configuration["Authentication:GitHub:ClientId"];
var githubSecret = builder.Configuration["Authentication:GitHub:ClientSecret"];

if (!string.IsNullOrWhiteSpace(githubId) &&
    !string.IsNullOrWhiteSpace(githubSecret))
{
    authBuilder.AddGitHub(options =>
    {
        options.ClientId = githubId;
        options.ClientSecret = githubSecret;
    });
}
Console.WriteLine($"GitHub: ID={(!string.IsNullOrWhiteSpace(githubId))}, Secret={(!string.IsNullOrWhiteSpace(githubSecret))}");

builder.Services.AddSession(opt =>
{
    opt.IdleTimeout = TimeSpan.FromMinutes(30);
    opt.Cookie.HttpOnly = true;
    opt.Cookie.IsEssential = true;
});

builder.Services.AddHttpClient();

builder.Services.Configure<StripeSettings>
    (builder.Configuration.GetSection("StripeSettings"));

builder.Services.Configure<RazorpaySettings>
    (builder.Configuration.GetSection("RazorpaySettings"));

builder.Services.Configure<TwilioSettings>
    (builder.Configuration.GetSection("Twilio"));

builder.Services.Configure<EmailSettings>
    (builder.Configuration.GetSection("EmailSettings"));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Add session
app.UseSession();
app.UseRouting();
app.UseAuthentication();

StripeConfiguration.ApiKey = builder.Configuration.GetSection("StripeSettings")["SecretKey"];

app.UseAuthorization();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{area=Customer}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
