using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Dtos;
using VeterinerKlinigiRandevuSistemi.Models;
using VeterinerKlinigiRandevuSistemi.Yardimcilar;

namespace VeterinerKlinigiRandevuSistemi.Controllers.Api;

// Üyenin kendi hayvanları için tam CRUD.
[Route("api/evcil-hayvanlar")]
[Authorize(Roles = Roller.Uye)]
public class EvcilHayvanlarController : ApiTemelController
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public EvcilHayvanlarController(UygulamaDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;

    private IQueryable<EvcilHayvan> KullanicininHayvanlari() =>
        _db.EvcilHayvanlar.Where(h => h.SahipId == KullaniciId);

    [HttpGet]
    [ProducesResponseType(typeof(List<EvcilHayvanDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listele()
    {
        var hayvanlar = await KullanicininHayvanlari()
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .Select(h => new EvcilHayvanDto(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo, h.FotografYolu))
            .ToListAsync();

        return Ok(hayvanlar);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EvcilHayvanDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Getir(int id)
    {
        var hayvan = await KullanicininHayvanlari()
            .AsNoTracking()
            .Where(h => h.Id == id)
            .Select(h => new EvcilHayvanDto(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo, h.FotografYolu))
            .FirstOrDefaultAsync();

        return hayvan is null ? NotFound() : Ok(hayvan);
    }

    [HttpPost]
    [ProducesResponseType(typeof(EvcilHayvanDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Ekle(EvcilHayvanKaydetDto dto)
    {
        // DTO geçersizse ApiController buraya gelmeden 400 döndürür.
        var hayvan = new EvcilHayvan
        {
            Ad = dto.Ad.Trim(),
            Tur = dto.Tur,
            Irk = string.IsNullOrWhiteSpace(dto.Irk) ? null : dto.Irk.Trim(),
            DogumTarihi = dto.DogumTarihi!.Value,
            Kilo = dto.Kilo!.Value,
            SahipId = KullaniciId
        };

        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();

        var sonuc = new EvcilHayvanDto(hayvan.Id, hayvan.Ad, hayvan.Tur, hayvan.Irk, hayvan.DogumTarihi, hayvan.Kilo, null);

        // 201 Created + "Location
        return CreatedAtAction(nameof(Getir), new { id = hayvan.Id }, sonuc);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Guncelle(int id, EvcilHayvanKaydetDto dto)
    {
        var hayvan = await KullanicininHayvanlari().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
        {
            return NotFound();
        }

        hayvan.Ad = dto.Ad.Trim();
        hayvan.Tur = dto.Tur;
        hayvan.Irk = string.IsNullOrWhiteSpace(dto.Irk) ? null : dto.Irk.Trim();
        hayvan.DogumTarihi = dto.DogumTarihi!.Value;
        hayvan.Kilo = dto.Kilo!.Value;

        await _db.SaveChangesAsync();
        return NoContent(); // 204: başarılı, geri gönderecek gövde yok
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await KullanicininHayvanlari().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
        {
            return NotFound();
        }

        //Randevu geçmişi olan hayvan silinemez
        if (await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
        {
            return Problem(
                detail: $"{hayvan.Ad} için kayıtlı randevular olduğu için silinemez.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var fotografYolu = hayvan.FotografYolu;
        _db.EvcilHayvanlar.Remove(hayvan); // Aşı kayıtları Cascade ile silinir
        await _db.SaveChangesAsync();

        // Fotoğraf dosyasını da sil
        if (!string.IsNullOrEmpty(fotografYolu))
        {
            var tamYol = Path.Combine(YuklemeAyarlari.Klasor, "hayvanlar", Path.GetFileName(fotografYolu));
            if (System.IO.File.Exists(tamYol))
            {
                System.IO.File.Delete(tamYol);
            }
        }

        return NoContent();
    }
}