using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models;

namespace VeterinerKlinigiRandevuSistemi.Guvenlik;

// Özel kimlik doğrulama şeması
public class McpAnahtariDogrulayici : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SemaAdi = "McpAnahtari";

    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly SignInManager<Kullanici> _girisYoneticisi;

    public McpAnahtariDogrulayici(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        UygulamaDbContext db,
        UserManager<Kullanici> kullaniciYoneticisi,
        SignInManager<Kullanici> girisYoneticisi)
        : base(options, logger, encoder)
    {
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _girisYoneticisi = girisYoneticisi;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var baslik = Request.Headers.Authorization.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult(); // Anahtar gönderilmemiş = sonuç: 401
        }

        var anahtar = baslik["Bearer ".Length..].Trim();
        if (string.IsNullOrEmpty(anahtar))
        {
            return AuthenticateResult.Fail("MCP anahtarı boş.");
        }

        // 2) Gelen anahtarın özetini al ve veritabanındaki özetlerle karşılaştır
        var ozet = McpAnahtarYardimcisi.OzetAl(anahtar);
        var kayit = await _db.UserTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.LoginProvider == McpAnahtarYardimcisi.Saglayici
                                   && t.Name == McpAnahtarYardimcisi.OzetAdi
                                   && t.Value == ozet);
        if (kayit is null)
        {
            return AuthenticateResult.Fail("Geçersiz veya iptal edilmiş MCP anahtarı.");
        }

        var kullanici = await _kullaniciYoneticisi.FindByIdAsync(kayit.UserId);
        if (kullanici is null)
        {
            return AuthenticateResult.Fail("Anahtarın sahibi bulunamadı.");
        }

        //Kullanıcının kimliğini ROLLERİYLE birlikte oluştur.
        var kimlik = await _girisYoneticisi.CreateUserPrincipalAsync(kullanici);
        var bilet = new AuthenticationTicket(kimlik, SemaAdi);
        return AuthenticateResult.Success(bilet);
    }
}