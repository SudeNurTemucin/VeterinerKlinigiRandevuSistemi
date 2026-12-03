using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiRandevuSistemi.Guvenlik;
using VeterinerKlinigiRandevuSistemi.Models;

namespace VeterinerKlinigiRandevuSistemi.Controllers;

// Adım 13: Giriş yapmış her kullanıcı kendi MCP anahtarını oluşturur / yeniler / iptal eder.
// Herkesin TEK anahtarı olur; yenisi oluşturulunca eskisi otomatik olarak geçersizleşir.
[Authorize]
public class McpAnahtariController : Controller
{
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public McpAnahtariController(UserManager<Kullanici> kullaniciYoneticisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // GET: /McpAnahtari
    public async Task<IActionResult> Index()
    {
        var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
        if (kullanici is null)
        {
            return Challenge();
        }

        // Anahtarın kendisini değil, sadece "var mı, ne zaman oluşturuldu" bilgisini okuyabiliyoruz
        ViewBag.OlusturmaZamani = await _kullaniciYoneticisi.GetAuthenticationTokenAsync(
            kullanici, McpAnahtarYardimcisi.Saglayici, McpAnahtarYardimcisi.TarihAdi);

        // Yeni oluşturulan anahtar TempData ile SADECE BİR KEZ gelir (sayfa yenilenince kaybolur)
        ViewBag.YeniAnahtar = TempData["YeniMcpAnahtari"] as string;
        ViewBag.McpAdresi = $"{Request.Scheme}://{Request.Host}/mcp";
        return View();
    }

    // POST: /McpAnahtari/Olustur
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur()
    {
        var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
        if (kullanici is null)
        {
            return Challenge();
        }

        var anahtar = McpAnahtarYardimcisi.YeniAnahtarUret();

        // Veritabanına SADECE özet yazılır. Aynı isimle yazınca eski özet silinir -> eski anahtar artık çalışmaz.
        await _kullaniciYoneticisi.SetAuthenticationTokenAsync(
            kullanici, McpAnahtarYardimcisi.Saglayici, McpAnahtarYardimcisi.OzetAdi,
            McpAnahtarYardimcisi.OzetAl(anahtar));
        await _kullaniciYoneticisi.SetAuthenticationTokenAsync(
            kullanici, McpAnahtarYardimcisi.Saglayici, McpAnahtarYardimcisi.TarihAdi,
            DateTime.Now.ToString("dd.MM.yyyy HH:mm"));

        TempData["YeniMcpAnahtari"] = anahtar;
        return RedirectToAction(nameof(Index));
    }

    // POST: /McpAnahtari/Iptal
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal()
    {
        var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
        if (kullanici is null)
        {
            return Challenge();
        }

        await _kullaniciYoneticisi.RemoveAuthenticationTokenAsync(
            kullanici, McpAnahtarYardimcisi.Saglayici, McpAnahtarYardimcisi.OzetAdi);
        await _kullaniciYoneticisi.RemoveAuthenticationTokenAsync(
            kullanici, McpAnahtarYardimcisi.Saglayici, McpAnahtarYardimcisi.TarihAdi);

        TempData["Basari"] = "MCP anahtarınız iptal edildi. Bu anahtarı kullanan asistanlar artık bağlanamaz.";
        return RedirectToAction(nameof(Index));
    }
}
