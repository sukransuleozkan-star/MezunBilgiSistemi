using Microsoft.AspNetCore.Authentication.Cookies; // Oturum (Cookie) bazlý giriþ iþlemleri için gerekli kütüphane
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// QuestPDF topluluk lisansý ayarý
QuestPDF.Settings.License = LicenseType.Community;

// 1. Servis Kayýtlarý 
builder.Services.AddControllersWithViews();

// DbContext kaydýnýz (Mevcut veritabaný baðlantýnýz korundu)
builder.Services.AddDbContext<MezunBilgiSistemi.Models.MezunContext>(options =>
    options.UseSqlServer(@"Server=localhost;Database=MezunBilgiDB;Trusted_Connection=True;TrustServerCertificate=True;"));

// Çerez (Cookie) Tabanlý Kimlik Doðrulama Servisi
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Giris/Index";              // Giriþ yapmamýþ kullanýcýlarý Giriþ sayfasýna yönlendirir
        options.AccessDeniedPath = "/Giris/Yetkisiz";    // Yetkisi (Yönetici rolü) yetmeyenleri uyarý sayfasýna yönlendirir
    });

// Yetkilendirme servisi
builder.Services.AddAuthorization();

var app = builder.Build();

// 2. HTTP olarak gelen istekleri otomatik olarak HTTPS adresine yönlendirir
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
// gelen URL'nin hangi controller ve action ile eþleþeceðini belirler 
app.UseRouting();

// DÝKKAT: Önce kimlik doðrulama (Authentication),
// hemen ardýndan yetkilendirme (Authorization) gelmelidir
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();