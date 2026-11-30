namespace VeterinerKlinigiRandevuSistemi.Dtos;

// DTO: API'nin dış dünyaya gösterdiği "vitrin" modeli.
//Entity modelini doğrudan döndürmek yerine, dış dünyaya gösterilecek alanları seçmek için kullanılır.

public record KlinikListeDto(
    int Id,
    string Ad,
    string Adres,
    string? Telefon,
    TimeOnly AcilisSaati,
    TimeOnly KapanisSaati,
    int HizmetSayisi,
    int VeterinerSayisi);

public record KlinikDetayDto(
    int Id,
    string Ad,
    string Adres,
    string? Telefon,
    TimeOnly AcilisSaati,
    TimeOnly KapanisSaati,
    List<HizmetDto> Hizmetler,
    List<VeterinerOzetDto> Veterinerler);

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret);

public record VeterinerOzetDto(int Id, string AdSoyad, List<string> UzmanlikAlanlari, List<int> HizmetIdleri);