using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiRandevuSistemi.Dtos;
using VeterinerKlinigiRandevuSistemi.Models;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Controllers.Api;

//Yönetici raporları. Sadece Admin; üye ya da veteriner 403 alır.
[Route("api/raporlar")]
[Authorize(Roles = Roller.Admin)]
[Tags("Raporlar (Admin)")]
public class RaporlarController : ApiTemelController
{
    private readonly IRaporServisi _raporServisi;

    public RaporlarController(IRaporServisi raporServisi)
    {
        _raporServisi = raporServisi;
    }

    [HttpGet("ozet")]
    [EndpointSummary("Genel özet")]
    [EndpointDescription("Duruma göre randevu sayıları, ciro (tamamlanan randevular), beklenen gelir, üye/hayvan/veteriner sayıları.")]
    [ProducesResponseType(typeof(GenelOzetDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Ozet([FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis)
    {
        if (TarihHatasi(baslangic, bitis) is { } hata) return hata;
        return Ok(await _raporServisi.GenelOzetAsync(baslangic, bitis));
    }

    [HttpGet("klinikler")]
    [EndpointSummary("Klinik bazında rapor")]
    [EndpointDescription("Her kliniğin randevu sayısı, tamamlanan sayısı, cirosu ve en çok tercih edilen hizmeti.")]
    [ProducesResponseType(typeof(List<KlinikRaporDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Klinikler([FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis)
    {
        if (TarihHatasi(baslangic, bitis) is { } hata) return hata;
        return Ok(await _raporServisi.KlinikRaporuAsync(baslangic, bitis));
    }

    [HttpGet("hizmetler")]
    [EndpointSummary("En çok tercih edilen hizmetler")]
    [EndpointDescription("Randevu sayısına göre ilk N hizmet. klinikId verilirse sadece o klinik.")]
    [ProducesResponseType(typeof(List<HizmetRaporDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Hizmetler(
        [FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis,
        [FromQuery] int? klinikId, [FromQuery] int adet = 5)
    {
        if (TarihHatasi(baslangic, bitis) is { } hata) return hata;
        if (adet < 1 || adet > 50)
        {
            return Problem(detail: "adet 1 ile 50 arasında olmalıdır.", statusCode: StatusCodes.Status400BadRequest);
        }
        return Ok(await _raporServisi.EnCokTercihEdilenHizmetlerAsync(baslangic, bitis, klinikId, adet));
    }

    [HttpGet("veterinerler")]
    [EndpointSummary("Veteriner performansı")]
    [EndpointDescription("Her veterinerin durumlara göre randevu sayıları, onay oranı ve cirosu.")]
    [ProducesResponseType(typeof(List<VeterinerRaporDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Veterinerler([FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis)
    {
        if (TarihHatasi(baslangic, bitis) is { } hata) return hata;
        return Ok(await _raporServisi.VeterinerPerformansiAsync(baslangic, bitis));
    }

    [HttpGet("aylik")]
    [EndpointSummary("Aylık rapor")]
    [EndpointDescription("Seçilen yılın 12 ayı için randevu sayısı, tamamlanan sayısı ve ciro. Yıl verilmezse bu yıl.")]
    [ProducesResponseType(typeof(List<AylikRaporDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Aylik([FromQuery] int? yil)
    {
        var secilenYil = yil ?? DateTime.Today.Year;
        if (secilenYil < 2000 || secilenYil > 2100)
        {
            return Problem(detail: "Geçerli bir yıl giriniz.", statusCode: StatusCodes.Status400BadRequest);
        }
        return Ok(await _raporServisi.AylikRaporAsync(secilenYil));
    }

    // Bitiş başlangıçtan önceyse 400, değilse null
    private IActionResult? TarihHatasi(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic is not null && bitis is not null && bitis < baslangic)
        {
            return Problem(detail: "Bitiş tarihi başlangıç tarihinden önce olamaz.", statusCode: StatusCodes.Status400BadRequest);
        }
        return null;
    }
}