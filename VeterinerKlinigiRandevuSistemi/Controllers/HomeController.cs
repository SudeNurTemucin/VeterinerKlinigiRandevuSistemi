using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Claims;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models;
using VeterinerKlinigiRandevuSistemi.Services;
using VeterinerKlinigiRandevuSistemi.ViewModels;

namespace VeterinerKlinigiRandevuSistemi.Controllers
{
    public class HomeController : Controller
    {
        private readonly UygulamaDbContext _db;
        private readonly IRandevuServisi _randevuServisi;

        public HomeController(UygulamaDbContext db, IRandevuServisi randevuServisi)
        {
            _db = db;
            _randevuServisi = randevuServisi;
        }

        //Ana sayfa herkese açık: klinikleri, hizmetlerini ve veterinerlerini tanıtır.
        public async Task<IActionResult> Index()
        {
            var model = new AnaSayfaViewModel
            {
                KlinikSayisi = await _db.Klinikler.CountAsync(),
                VeterinerSayisi = await _db.Veterinerler.CountAsync(),
                HizmetSayisi = await _db.Hizmetler.CountAsync(),

                //Projeksiyon: sadece kartta gereken alanlar SQL'den çekilir
                Klinikler = await _db.Klinikler
                    .AsNoTracking()
                    .OrderBy(k => k.Ad)
                    .Select(k => new KlinikKarti
                    {
                        Id = k.Id,
                        Ad = k.Ad,
                        Adres = k.Adres,
                        Telefon = k.Telefon,
                        AcilisSaati = k.AcilisSaati,
                        KapanisSaati = k.KapanisSaati,
                        Hizmetler = k.Hizmetler
                            .OrderBy(h => h.Ad)
                            .Select(h => new HizmetKarti { Ad = h.Ad, SureDakika = h.SureDakika, Ucret = h.Ucret })
                            .ToList(),
                        Veterinerler = k.Veterinerler
                            .OrderBy(v => v.Ad)
                            .Select(v => new VeterinerKarti { Ad = v.Ad, Soyad = v.Soyad })
                            .ToList()
                    })
                    .ToListAsync()
            };

            //Üye giriş yaptıysa: en yakın aktif (bekleyen/onaylı) randevusu "randevu fişi" olarak gösterilir.
            if (User.IsInRole(Roller.Uye))
            {
                var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
                var randevular = await _randevuServisi.KullanicininRandevulariAsync(kullaniciId);
                model.SiradakiRandevu = randevular
                    .Where(r => r.Aktif && r.Baslangic >= DateTime.Now)
                    .OrderBy(r => r.Baslangic)
                    .FirstOrDefault();
            }

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }


        public IActionResult Durum(int kod)
        {
            var yenidenCalistirma = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();

            ViewData["Kod"] = kod;
            ViewData["IstenenAdres"] = yenidenCalistirma?.OriginalPath;
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}