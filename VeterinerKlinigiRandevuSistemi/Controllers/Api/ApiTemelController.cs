using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiRandevuSistemi.Dtos;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.Controllers.Api;

[ApiController]
[Produces("application/json")]
public abstract class ApiTemelController : ControllerBase
{
    // Servisin sonucunu doğru HTTP koduna çeviren TEK yer.
    // Başarı -> 200 OK, Gecersiz -> 400, Bulunamadi -> 404, Cakisma -> 409
    protected IActionResult SonucuYanitla(RandevuSonucu sonuc)
    {
        if (sonuc.Basarili)
        {
            return Ok(new IslemSonucuDto(sonuc.Mesaj, sonuc.RandevuId));
        }

        var durumKodu = sonuc.HataTuru switch
        {
            SonucHataTuru.Bulunamadi => StatusCodes.Status404NotFound,
            SonucHataTuru.Cakisma => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };

        return Problem(detail: sonuc.Mesaj, statusCode: durumKodu);
    }
}