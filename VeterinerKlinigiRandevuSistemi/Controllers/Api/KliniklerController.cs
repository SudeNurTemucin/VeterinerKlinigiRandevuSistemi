using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Dtos;

namespace VeterinerKlinigiRandevuSistemi.Controllers.Api;

// Klinik bilgisi herkese açık. Sadece okuma vardır; ekleme/düzenleme Admin panelindedir.
[Route("api/klinikler")]
[AllowAnonymous]
public class KliniklerController : ApiTemelController
{
    private readonly UygulamaDbContext _db;

    public KliniklerController(UygulamaDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<KlinikListeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listele([FromQuery] string? ara)
    {
        var sorgu = _db.Klinikler.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(ara))
        {
            var aranan = ara.Trim();
            sorgu = sorgu.Where(k => k.Ad.Contains(aranan) || k.Adres.Contains(aranan));
        }

        var klinikler = await sorgu
            .OrderBy(k => k.Ad)
            .Select(k => new KlinikListeDto(
                k.Id, k.Ad, k.Adres, k.Telefon, k.AcilisSaati, k.KapanisSaati,
                k.Hizmetler.Count(),
                k.Veterinerler.Count()))
            .ToListAsync();

        return Ok(klinikler);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(KlinikDetayDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Getir(int id)
    {
        var klinik = await _db.Klinikler
            .AsNoTracking()
            .Where(k => k.Id == id)
            .Select(k => new KlinikDetayDto(
                k.Id, k.Ad, k.Adres, k.Telefon, k.AcilisSaati, k.KapanisSaati,
                k.Hizmetler
                    .OrderBy(h => h.Ad)
                    .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret))
                    .ToList(),
                k.Veterinerler
                    .OrderBy(v => v.Ad)
                    .Select(v => new VeterinerOzetDto(
                        v.Id,
                        "Dr. " + v.Ad + " " + v.Soyad,
                        v.UzmanlikAlanlari.Select(u => u.Ad).ToList(),
                        v.Hizmetler.Select(h => h.Id).ToList()))
                    .ToList()))
            .FirstOrDefaultAsync();

        if (klinik is null)
        {
            return NotFound(); // 404
        }

        return Ok(klinik); // 200
    }
}