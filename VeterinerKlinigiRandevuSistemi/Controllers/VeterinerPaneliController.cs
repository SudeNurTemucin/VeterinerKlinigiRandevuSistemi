using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models;
using VeterinerKlinigiRandevuSistemi.Services;
using VeterinerKlinigiRandevuSistemi.ViewModels;

namespace VeterinerKlinigiRandevuSistemi.Controllers;

[Authorize(Roles = Roller.Veteriner)]
public class VeterinerPaneliController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly IRandevuServisi _randevuServisi;

    public VeterinerPaneliController(UygulamaDbContext db, UserManager<Kullanici> kullaniciYoneticisi,
        IRandevuServisi randevuServisi)
    {
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _randevuServisi = randevuServisi;
    }

    private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;

    public async Task<IActionResult> Index()
    {
        // Hesaba bağlı veteriner kaydı var mı?
        var veteriner = await _db.Veterinerler
            .AsNoTracking()
            .Where(v => v.KullaniciId == KullaniciId)
            .Select(v => new { v.Ad, v.Soyad, KlinikAdi = v.Klinik!.Ad })
            .FirstOrDefaultAsync();

        if (veteriner is null)
        {
            TempData["Hata"] = "Hesabınıza bağlı bir veteriner kaydı bulunamadı. Lütfen yöneticiye başvurun.";
            return RedirectToAction("Index", "Home");
        }

        ViewBag.VeterinerAdi = $"Dr. {veteriner.Ad} {veteriner.Soyad}";
        ViewBag.KlinikAdi = veteriner.KlinikAdi;

        var randevular = await _randevuServisi.VeterinerinRandevulariAsync(KullaniciId);
        return View(randevular);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var sonuc = await _randevuServisi.RandevuOnaylaAsync(KullaniciId, id);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id)
    {
        var sonuc = await _randevuServisi.RandevuReddetAsync(KullaniciId, id);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    //randevu ayrıntısı + muayene notu formu
    public async Task<IActionResult> Muayene(int id)
    {
        var detay = await _randevuServisi.VeterinerinRandevuDetayiAsync(KullaniciId, id);
        if (detay is null)
        {
            return NotFound();
        }

        var model = new MuayeneNotuFormViewModel
        {
            Randevu = detay,
            // Not daha önce yazıldıysa form dolu gelir
            Teshis = detay.Teshis ?? string.Empty,
            Tedavi = detay.Tedavi,
            Notlar = detay.Notlar
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Muayene(int id, MuayeneNotuFormViewModel model)
    {
        var detay = await _randevuServisi.VeterinerinRandevuDetayiAsync(KullaniciId, id);
        if (detay is null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var sonuc = await _randevuServisi.MuayeneNotuKaydetAsync(
                KullaniciId, id, new MuayeneNotuTalebi(model.Teshis, model.Tedavi, model.Notlar));

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
        }

        model.Randevu = detay;
        return View(model);
    }
}