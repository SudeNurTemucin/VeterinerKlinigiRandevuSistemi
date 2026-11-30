using System.ComponentModel.DataAnnotations;
using VeterinerKlinigiRandevuSistemi.Services;
using VeterinerKlinigiRandevuSistemi.Yardimcilar;

namespace VeterinerKlinigiRandevuSistemi.Dtos;
public record RandevuDto(
    int Id,
    string HayvanAdi,
    string HayvanTuru,
    string SahipAdi,
    string VeterinerAdi,
    string KlinikAdi,
    string HizmetAdi,
    DateTime Baslangic,
    DateTime Bitis,
    decimal Ucret,
    string Durum,          
    string DurumMetni,     
    string? Aciklama,
    bool MuayeneNotuVar);

public record MuayeneNotuDto(string Teshis, string? Tedavi, string? Notlar, DateTime? KayitZamani);

public record RandevuDetayDto(RandevuDto Randevu, MuayeneNotuDto? MuayeneNotu, List<GecmisMuayeneDto> GecmisMuayeneler);

public record GecmisMuayeneDto(DateTime Tarih, string VeterinerAdi, string HizmetAdi, string Teshis, string? Tedavi);

// Başarılı işlemlerde dönen kısa cevap
public record IslemSonucuDto(string Mesaj, int? RandevuId);

public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçiniz.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner seçiniz.")]
    public int VeterinerId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçiniz.")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Başlangıç zamanı zorunludur.")]
    public DateTime? Baslangic { get; set; }

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    public string? Aciklama { get; set; }
}

public class MuayeneNotuKaydetDto
{
    [Required(ErrorMessage = "Teşhis zorunludur.")]
    [StringLength(500, ErrorMessage = "Teşhis en fazla 500 karakter olabilir.")]
    public string Teshis { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Tedavi en fazla 1000 karakter olabilir.")]
    public string? Tedavi { get; set; }

    [StringLength(1000, ErrorMessage = "Notlar en fazla 1000 karakter olabilir.")]
    public string? Notlar { get; set; }
}

// Servisin modellerini (RandevuOzeti, RandevuDetayi) API DTO'larına çevirir.
public static class RandevuDtoDonusturucu
{
    public static RandevuDto ToDto(this RandevuOzeti r) => new(
        r.Id, r.HayvanAdi, r.HayvanTuru, r.SahipAdi, r.VeterinerAdi, r.KlinikAdi, r.HizmetAdi,
        r.Baslangic, r.Bitis, r.Ucret,
        r.Durum.ToString(), DurumYardimcisi.Metin(r.Durum),
        r.Aciklama, r.MuayeneNotuVar);

    public static RandevuDetayDto ToDto(this RandevuDetayi d) => new(
        ((RandevuOzeti)d).ToDto(),
        d.MuayeneNotuVar ? new MuayeneNotuDto(d.Teshis!, d.Tedavi, d.Notlar, d.MuayeneZamani) : null,
        d.GecmisMuayeneler
            .Select(g => new GecmisMuayeneDto(g.Tarih, g.VeterinerAdi, g.HizmetAdi, g.Teshis, g.Tedavi))
            .ToList());
}