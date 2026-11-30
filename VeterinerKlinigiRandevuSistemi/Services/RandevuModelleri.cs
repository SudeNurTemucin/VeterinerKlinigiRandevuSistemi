using VeterinerKlinigiRandevuSistemi.Models;

namespace VeterinerKlinigiRandevuSistemi.Services;
public record RandevuTalebi(
    string KullaniciId,
    int EvcilHayvanId,
    int VeterinerId,
    int HizmetId,
    DateTime Baslangic,
    string? Aciklama);

public record MuayeneNotuTalebi(string Teshis, string? Tedavi, string? Notlar);

// Hatanın türü. MVC sadece mesajı gösterir; API bu türü doğru HTTP koduna çevirir.
public enum SonucHataTuru
{
    Yok,          // Başarılı
    Gecersiz,     // 400 Bad Request: istek kurala uymuyor 
    Bulunamadi,   // 404 Not Found: kayıt yok ya da kullanıcıya ait değil
    Cakisma       // 409 Conflict: kaydın şu anki durumu buna izin vermiyor 
}

public record RandevuSonucu(bool Basarili, string Mesaj, int? RandevuId = null, SonucHataTuru HataTuru = SonucHataTuru.Yok)
{
    public static RandevuSonucu Tamam(string mesaj, int? randevuId = null) => new(true, mesaj, randevuId);
    public static RandevuSonucu Hata(string mesaj) => new(false, mesaj, null, SonucHataTuru.Gecersiz);
    public static RandevuSonucu Bulunamadi(string mesaj) => new(false, mesaj, null, SonucHataTuru.Bulunamadi);
    public static RandevuSonucu Cakisma(string mesaj) => new(false, mesaj, null, SonucHataTuru.Cakisma);
}

//Randevu listesi için özet modeli. MVC ve API aynı modeli kullanır.
public class RandevuOzeti
{
    public int Id { get; set; }
    public string HayvanAdi { get; set; } = string.Empty;
    public string HayvanTuru { get; set; } = string.Empty;   
    public string SahipAdi { get; set; } = string.Empty;     
    public string VeterinerAdi { get; set; } = string.Empty;
    public string KlinikAdi { get; set; } = string.Empty;
    public string HizmetAdi { get; set; } = string.Empty;
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public decimal Ucret { get; set; }
    public RandevuDurumu Durum { get; set; }
    public string? Aciklama { get; set; }
    public bool MuayeneNotuVar { get; set; }                

    // Bekleyen veya onaylı randevu = "aktif" randevu 
    public bool Aktif => Durum == RandevuDurumu.Bekliyor || Durum == RandevuDurumu.Onaylandi;

    // İptal butonu sadece bekleyen/onaylı ve henüz başlamamış randevularda görünür
    public bool IptalEdilebilir => Aktif && Baslangic > DateTime.Now;

    // Onay/Red sadece bekleyen ve henüz başlamamış randevularda
    public bool Onaylanabilir => Durum == RandevuDurumu.Bekliyor && Baslangic > DateTime.Now;
    public bool MuayeneYazilabilir =>
        (Durum == RandevuDurumu.Onaylandi && Baslangic.Date <= DateTime.Today)
        || Durum == RandevuDurumu.Tamamlandi;
}

public class RandevuDetayi : RandevuOzeti
{
    public int EvcilHayvanId { get; set; }
    public string? HayvanIrki { get; set; }
    public DateOnly HayvanDogumTarihi { get; set; }
    public decimal HayvanKilo { get; set; }
    public string? SahipEposta { get; set; }
    public string? SahipTelefon { get; set; }

    // Muayene notu
    public string? Teshis { get; set; }
    public string? Tedavi { get; set; }
    public string? Notlar { get; set; }
    public DateTime? MuayeneZamani { get; set; }

    // Aynı hayvanın önceki muayeneleri (hasta geçmişi)
    public List<GecmisMuayene> GecmisMuayeneler { get; set; } = new();
}

public class GecmisMuayene
{
    public DateTime Tarih { get; set; }
    public string VeterinerAdi { get; set; } = string.Empty;
    public string HizmetAdi { get; set; } = string.Empty;
    public string Teshis { get; set; } = string.Empty;
    public string? Tedavi { get; set; }
}