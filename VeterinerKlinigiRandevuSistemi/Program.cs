using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Scalar.AspNetCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Guvenlik;
using VeterinerKlinigiRandevuSistemi.Mcp;
using VeterinerKlinigiRandevuSistemi.Models;
using VeterinerKlinigiRandevuSistemi.Services;
using VeterinerKlinigiRandevuSistemi.Yardimcilar;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    // Model binding hata mesajlarını Türkçeleştir.
    var mesajlar = options.ModelBindingMessageProvider;
    mesajlar.SetValueMustBeANumberAccessor(alan => $"{alan} alanına geçerli bir sayı giriniz.");
    mesajlar.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    mesajlar.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} alanı için geçersiz.");
    mesajlar.SetValueIsInvalidAccessor(deger => $"'{deger}' değeri geçersiz.");
});

builder.Services.AddDbContext<UygulamaDbContext>(options =>       //EF Core + SQLite
    options.UseSqlite(builder.Configuration.GetConnectionString("VarsayilanBaglanti")));

builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>  //Identity
{
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredUniqueChars = 1;

    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<UygulamaDbContext>()
.AddDefaultTokenProviders()
.AddErrorDescriber<TurkceIdentityHatalari>();   //Kayıt/giriş hata mesajları Türkçe

//Randevu iş kuralları servisi MVC, API ve MCP aynı servisi kullanır.
//Scoped: her HTTP isteği için bir tane oluşturulur, DbContext ile aynı ömür.
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();

//Rapor servisi
builder.Services.AddScoped<IRaporServisi, RaporServisi>();

//OpenAPI dokümanı. /api altındaki controller'ları tarayıp JSON bir "API sözleşmesi" üretir.
builder.Services.AddOpenApi();

//MCP sunucusu. Yapay zekâ asistanları /mcp adresinden araçlarımızı çağırabilir.
builder.Services.AddHttpContextAccessor();   //Araçların beni kim çağırdı? sorusunu cevaplaması için
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<VeterinerMcpAraclari>();

//MCP için ikinci kimlik doğrulama şeması: "Authorization: Bearer <anahtar>" başlığı.
//Varsayılan şema hâlâ çerez; bu şema sadece açıkça istendiği yerde (/mcp) kullanılır.
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtariDogrulayici>(McpAnahtariDogrulayici.SemaAdi, null);

//MCP politikası: kimlik sadece MCP anahtarından gelir (ve giriş zorunlu.
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("McpPolitikasi", politika => politika
        .AddAuthenticationSchemes(McpAnahtariDogrulayici.SemaAdi)
        .RequireAuthenticatedUser());

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";

    //API istekleri giriş sayfasına yönlendirilmez, doğru HTTP kodu alır.
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized; //Giriş yapılmamış
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;    //Giriş var ama rol yetmiyor
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

var app = builder.Build();

//Başlangıç verisi migration + roller + admin
using (var scope = app.Services.CreateScope())
{
    await BaslangicVerisi.YukleAsync(scope.ServiceProvider);
}


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api")
            && !context.Request.Path.StartsWithSegments("/mcp"),
    dal => dal.UseStatusCodePagesWithReExecute("/Home/Durum", "?kod={0}"));

//Kullanıcı fotoğrafları proje klasörünün dışında.
//MapStaticAssets sadece derleme anındaki dosyaları sunar; sonradan yüklenenler için UseStaticFiles gerekir.
Directory.CreateDirectory(YuklemeAyarlari.Klasor);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(YuklemeAyarlari.Klasor),
    RequestPath = YuklemeAyarlari.UrlOnEki   // "/yuklemeler"
});

var turkce = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkce),
    SupportedCultures = new List<CultureInfo> { turkce },
    SupportedUICultures = new List<CultureInfo> { turkce }
});

app.UseRouting();
app.UseAuthentication(); //"Sen kimsin?"
app.UseAuthorization();  //"Buna yetkin var mı?"
app.MapStaticAssets();

//API dokümanı sadece geliştirme ortamında açık.
//  /openapi/v1.json -> makinenin okuyacağı sözleşme
//  /scalar          -> insanın okuyacağı, deneme yapılabilen arayüz
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

//MCP uç noktası. Yapay zekâ asistanları /mcp adresinden araçlarımızı çağırabilir.
app.MapMcp("/mcp")
    .RequireAuthorization("McpPolitikasi");   //Anahtarsız istek -> 401

app.MapControllerRoute(  //Admin Area
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();