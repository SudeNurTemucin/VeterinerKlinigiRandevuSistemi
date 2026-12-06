using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.ViewModels;

// Ana sayfada gösterilen özet bilgiler ve klinik kartları
public class AnaSayfaViewModel
{
    public int KlinikSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int HizmetSayisi { get; set; }
    public List<KlinikKarti> Klinikler { get; set; } = new();

    // Giriş yapan üyenin en yakın aktif randevusu (yoksa veya üye değilse null).
    public RandevuOzeti? SiradakiRandevu { get; set; }
}

public class KlinikKarti
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Adres { get; set; } = string.Empty;
    public string? Telefon { get; set; }
    public TimeOnly AcilisSaati { get; set; }
    public TimeOnly KapanisSaati { get; set; }
    public List<HizmetKarti> Hizmetler { get; set; } = new();
    public List<VeterinerKarti> Veterinerler { get; set; } = new();

    // Şu anki saat, kliniğin açılış-kapanış aralığında mı?
    public bool SuAnAcik
    {
        get
        {
            var simdi = TimeOnly.FromDateTime(DateTime.Now);
            return simdi >= AcilisSaati && simdi < KapanisSaati;
        }
    }
}

public class HizmetKarti
{
    public string Ad { get; set; } = string.Empty;
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }

    // Küsuratsız ücretlerde ",00" yazmasın: 750,00 TL -> 750 TL, 450,50 TL olduğu gibi kalır
    public string UcretMetni => Ucret % 1 == 0 ? Ucret.ToString("C0") : Ucret.ToString("C");
}

public class VeterinerKarti
{
    public string Ad { get; set; } = string.Empty;
    public string Soyad { get; set; } = string.Empty;

    public string AdSoyad => $"Dr. {Ad} {Soyad}";

    // Yuvarlak simgede gösterilecek baş harfler
    public string BasHarfler =>
        $"{(Ad.Length > 0 ? Ad[0] : ' ')}{(Soyad.Length > 0 ? Soyad[0] : ' ')}".Trim().ToUpper(new System.Globalization.CultureInfo("tr-TR"));
}