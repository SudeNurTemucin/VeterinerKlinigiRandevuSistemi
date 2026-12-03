namespace VeterinerKlinigiRandevuSistemi.ViewModels;

public class AnaSayfaViewModel
{
    public int KlinikSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int HizmetSayisi { get; set; }
    public List<KlinikKarti> Klinikler { get; set; } = new();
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
    public List<string> Veterinerler { get; set; } = new();
}

public class HizmetKarti
{
    public string Ad { get; set; } = string.Empty;
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
}