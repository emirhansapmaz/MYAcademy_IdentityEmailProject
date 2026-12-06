using Microsoft.AspNetCore.Identity;
using MYAcademy_IdentityEmailProject.Context;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<EmailContext>();

builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 6;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;

    options.User.RequireUniqueEmail = true;

    // E-posta adresini doğrulamayan kullanıcıların giriş yapmasını engeller (Madde 02).
    options.SignIn.RequireConfirmedEmail = true;

    // Başarısız giriş denemelerinin sınırlandırılması (Madde 03 - Brute-force koruması).
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.AllowedForNewUsers = true;
})
    .AddEntityFrameworkStores<EmailContext>()
    .AddErrorDescriber<CustomIdentityValidator>()
    .AddDefaultTokenProviders();

// Cookie ve yönlendirme ayarları (Madde 03)
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Login/SignIn";
    options.AccessDeniedPath = "/ErrorPages/Page403";
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;
});

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Madde 11: Case'de istenen 6 zorunlu etiketin (İş, Kişisel, Önemli, Eğitim, Finans, Diğer)
// veritabanında eksik olanlarını uygulama başlangıcında otomatik ekler (var olanlara dokunmaz).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EmailContext>();
    var requiredCategories = new[] { "İş", "Kişisel", "Önemli", "Eğitim", "Finans", "Diğer" };
    var existingNames = db.Categories.Select(c => c.CategoryName).ToList();

    bool addedAny = false;
    foreach (var catName in requiredCategories)
    {
        if (!existingNames.Any(e => string.Equals(e, catName, StringComparison.OrdinalIgnoreCase)))
        {
            db.Categories.Add(new Category { CategoryName = catName });
            addedAny = true;
        }
    }

    if (addedAny)
    {
        db.SaveChanges();
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/ErrorPages/Page500");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStatusCodePagesWithReExecute("/ErrorPages/Page{0}", "?statusCode={0}");

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
