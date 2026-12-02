using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Mcp;

//Asistan aracın ne işe yaradığını sadece description metinlerinden anlar.
[McpServerToolType]
public class VeterinerMcpAraclari
{
    private readonly UygulamaDbContext _db;
    private readonly IRandevuServisi _randevuServisi;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public VeterinerMcpAraclari(UygulamaDbContext db, IRandevuServisi randevuServisi,
        IHttpContextAccessor httpContextAccessor, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _db = db;
        _randevuServisi = randevuServisi;
        _httpContextAccessor = httpContextAccessor;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    //Okuma araçları, randevu alacak üyenin öncelikle hangi kliniklerde hangi hizmetleri ve hangi veterinerleri bulabileceğini öğrenmesini sağlar.
    [McpServerTool(Name = "klinikleri_listele", ReadOnly = true)]
    [Description("Tüm veteriner kliniklerini; her kliniğin hizmetlerini (id, ad, süre, ücret) ve veterinerlerini (id, ad, verdiği hizmet id'leri) listeler. Randevu almadan önce hizmetId ve veterinerId bulmak için kullanılır.")]
    public async Task<string> KlinikleriListele()
    {
        var klinikler = await _db.Klinikler
            .AsNoTracking()
            .OrderBy(k => k.Ad)
            .Select(k => new
            {
                k.Id,
                k.Ad,
                k.Adres,
                Hizmetler = k.Hizmetler
                    .OrderBy(h => h.Ad)
                    .Select(h => new { h.Id, h.Ad, h.SureDakika, h.Ucret })
                    .ToList(),
                Veterinerler = k.Veterinerler
                    .OrderBy(v => v.Ad)
                    .Select(v => new
                    {
                        v.Id,
                        AdSoyad = "Dr. " + v.Ad + " " + v.Soyad,
                        HizmetIdleri = v.Hizmetler.Select(h => h.Id).ToList()
                    })
                    .ToList()
            })
            .ToListAsync();

        return JsonSerializer.Serialize(klinikler, JsonAyarlari);
    }

    //Okuma araçları, randevu alacak üyenin öncelikle hangi kliniklerde hangi hizmetleri ve hangi veterinerleri bulabileceğini öğrenmesini sağlar.
    [McpServerTool(Name = "musait_saatleri_getir", ReadOnly = true)]
    [Description("Bir veterinerin, belirli bir hizmet için, belirli bir gündeki boş randevu başlangıç saatlerini (HH:mm) döndürür.")]
    public async Task<string> MusaitSaatleriGetir(
        [Description("Veterinerin id'si (klinikleri_listele sonucundan)")] int veterinerId,
        [Description("Hizmetin id'si (klinikleri_listele sonucundan)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-05")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
        {
            return "HATA: Tarih yyyy-MM-dd biçiminde olmalıdır. Örnek: 2026-12-05";
        }

        var saatler = await _randevuServisi.MusaitSaatleriGetirAsync(veterinerId, hizmetId, gun);
        if (saatler.Count == 0)
        {
            return $"{gun:dd.MM.yyyy} için boş saat yok (veteriner o gün çalışmıyor, bu hizmeti vermiyor veya tüm saatler dolu).";
        }

        return $"{gun:dd.MM.yyyy} için boş saatler: {string.Join(", ", saatler.Select(s => s.ToString("HH:mm")))}";
    }

    //Yazma aracı, randevu alacak üyenin kendi evcil hayvanı için randevu oluşturmasını sağlar. Randevu 'Onay bekliyor' durumunda açılır, veterinerin onaylaması gerekir.
    [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false)]
    [Description("Giriş yapmış üyenin evcil hayvanı için randevu oluşturur. Randevu 'Onay bekliyor' durumunda açılır, veterinerin onaylaması gerekir. Önce musait_saatleri_getir ile boş bir saat seçilmelidir.")]
    public async Task<string> RandevuOlustur(
        [Description("Üyenin kendi evcil hayvanının adı. Örnek: Pamuk")] string hayvanAdi,
        [Description("Veterinerin id'si")] int veterinerId,
        [Description("Hizmetin id'si")] int hizmetId,
        [Description("Başlangıç, yyyy-MM-dd HH:mm biçiminde. Örnek: 2026-12-05 14:30")] string baslangic,
        [Description("İsteğe bağlı not: şikâyet veya açıklama")] string? aciklama = null)
    {
        //Kimlik: Aracı çağıran kişi
        var kullanici = _httpContextAccessor.HttpContext?.User;
        if (kullanici?.Identity?.IsAuthenticated != true || !kullanici.IsInRole(Roller.Uye))
        {
            return "HATA: Randevu oluşturmak için üye olarak giriş yapılmış olmalıdır.";
        }
        var kullaniciId = _kullaniciYoneticisi.GetUserId(kullanici)!;

        if (!DateTime.TryParseExact(baslangic, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var zaman))
        {
            return "HATA: Başlangıç yyyy-MM-dd HH:mm biçiminde olmalıdır. Örnek: 2026-12-05 14:30";
        }

        // Hayvanı adı ile buluyoruz ama sadece bu kullanıcının hayvanları arasında = IDOR koruması
        var hayvan = await _db.EvcilHayvanlar
            .AsNoTracking()
            .Where(h => h.SahipId == kullaniciId && h.Ad.ToLower() == hayvanAdi.Trim().ToLower())
            .Select(h => new { h.Id, h.Ad })
            .FirstOrDefaultAsync();
        if (hayvan is null)
        {
            var adlar = await _db.EvcilHayvanlar
                .Where(h => h.SahipId == kullaniciId)
                .Select(h => h.Ad)
                .ToListAsync();
            return $"HATA: '{hayvanAdi}' adında bir evcil hayvanınız yok. Hayvanlarınız: {string.Join(", ", adlar)}";
        }

        //MVC ve API ile aynı servis, aynı kurallar
        var sonuc = await _randevuServisi.RandevuOlusturAsync(
            new RandevuTalebi(kullaniciId, hayvan.Id, veterinerId, hizmetId, zaman, aciklama));

        return sonuc.Basarili
            ? $"BAŞARILI: {sonuc.Mesaj} (Randevu no: {sonuc.RandevuId})"
            : $"HATA: {sonuc.Mesaj}";
    }
}