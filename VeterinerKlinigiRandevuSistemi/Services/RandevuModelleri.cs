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
public record RandevuSonucu(bool Basarili, string Mesaj, int? RandevuId = null)
{
    public static RandevuSonucu Tamam(string mesaj, int? randevuId = null) => new(true, mesaj, randevuId);
    public static RandevuSonucu Hata(string mesaj) => new(false, mesaj);
}

//Randevu listesi için özet model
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
    public bool Aktif => Durum == RandevuDurumu.Bekliyor || Durum == RandevuDurumu.Onaylandi;

    // İptal butonu sadece bekleyen/onaylı ve henüz başlamamış randevularda görünür
    public bool IptalEdilebilir => Aktif && Baslangic > DateTime.Now;

    //Onay/Red sadece bekleyen ve henüz başlamamış randevularda
    public bool Onaylanabilir => Durum == RandevuDurumu.Bekliyor && Baslangic > DateTime.Now;

    //Muayene notu, onaylı randevunun günü geldiyse yazılır; tamamlananın notu düzenlenebilir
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

    public string? Teshis { get; set; }
    public string? Tedavi { get; set; }
    public string? Notlar { get; set; }
    public DateTime? MuayeneZamani { get; set; }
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