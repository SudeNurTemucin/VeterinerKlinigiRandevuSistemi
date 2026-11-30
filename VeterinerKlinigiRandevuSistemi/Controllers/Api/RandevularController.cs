using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiRandevuSistemi.Dtos;
using VeterinerKlinigiRandevuSistemi.Models;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Controllers.Api;

[Route("api/randevular")]
[Authorize(Roles = Roller.Uye + "," + Roller.Veteriner)]
public class RandevularController : ApiTemelController
{
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly IRandevuServisi _randevuServisi;

    public RandevularController(UserManager<Kullanici> kullaniciYoneticisi, IRandevuServisi randevuServisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _randevuServisi = randevuServisi;
    }

    private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;
    private bool VeterinerMi => User.IsInRole(Roller.Veteriner);

    [HttpGet]
    [ProducesResponseType(typeof(List<RandevuDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listele([FromQuery] RandevuDurumu? durum)
    {
        var randevular = VeterinerMi
            ? await _randevuServisi.VeterinerinRandevulariAsync(KullaniciId)
            : await _randevuServisi.KullanicininRandevulariAsync(KullaniciId);
        var sonuc = randevular
            .Where(r => durum is null || r.Durum == durum)
            .Select(r => r.ToDto())
            .ToList();

        return Ok(sonuc);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RandevuDetayDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Getir(int id)
    {
        var detay = VeterinerMi
            ? await _randevuServisi.VeterinerinRandevuDetayiAsync(KullaniciId, id)
            : await _randevuServisi.KullanicininRandevuDetayiAsync(KullaniciId, id);

        return detay is null ? NotFound() : Ok(detay.ToDto());
    }

    [HttpGet("musait-saatler")]
    [Authorize(Roles = Roller.Uye)]
    [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
    public async Task<IActionResult> MusaitSaatler([FromQuery] int veterinerId, [FromQuery] int hizmetId, [FromQuery] DateOnly tarih)
    {
        var saatler = await _randevuServisi.MusaitSaatleriGetirAsync(veterinerId, hizmetId, tarih);
        return Ok(saatler.Select(s => s.ToString("HH:mm")));
    }

    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    [ProducesResponseType(typeof(RandevuDetayDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Olustur(RandevuOlusturDto dto)
    {
    
        var talep = new RandevuTalebi(
            KullaniciId, dto.EvcilHayvanId, dto.VeterinerId, dto.HizmetId, dto.Baslangic!.Value, dto.Aciklama);

        var sonuc = await _randevuServisi.RandevuOlusturAsync(talep);
        if (!sonuc.Basarili)
        {
            return SonucuYanitla(sonuc); // 400 / 404 / 409
        }

        var detay = await _randevuServisi.KullanicininRandevuDetayiAsync(KullaniciId, sonuc.RandevuId!.Value);
        return CreatedAtAction(nameof(Getir), new { id = sonuc.RandevuId }, detay!.ToDto()); // 201
    }

    [HttpPost("{id:int}/iptal")]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> IptalEt(int id)
        => SonucuYanitla(await _randevuServisi.RandevuIptalEtAsync(KullaniciId, id));

    [HttpPost("{id:int}/onayla")]
    [Authorize(Roles = Roller.Veteriner)]
    public async Task<IActionResult> Onayla(int id)
        => SonucuYanitla(await _randevuServisi.RandevuOnaylaAsync(KullaniciId, id));

    [HttpPost("{id:int}/reddet")]
    [Authorize(Roles = Roller.Veteriner)]
    public async Task<IActionResult> Reddet(int id)
        => SonucuYanitla(await _randevuServisi.RandevuReddetAsync(KullaniciId, id));

    [HttpPut("{id:int}/muayene-notu")]
    [Authorize(Roles = Roller.Veteriner)]
    public async Task<IActionResult> MuayeneNotuKaydet(int id, MuayeneNotuKaydetDto dto)
        => SonucuYanitla(await _randevuServisi.MuayeneNotuKaydetAsync(
            KullaniciId, id, new MuayeneNotuTalebi(dto.Teshis, dto.Tedavi, dto.Notlar)));
}