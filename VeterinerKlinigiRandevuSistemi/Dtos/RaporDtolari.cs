namespace VeterinerKlinigiRandevuSistemi.Dtos;

//Yönetici raporları. Hepsi sadece okuma get ve sadece Admin.
// "Ciro" = Tamamlanan randevuların ücret toplamı (iptal/red edilenler para getirmez).

public record GenelOzetDto(
    DateOnly? Baslangic,
    DateOnly? Bitis,
    int ToplamRandevu,
    Dictionary<string, int> DurumaGoreSayilar, 
    decimal Ciro,
    decimal BeklenenGelir,  // Bekleyen + onaylı randevuların toplam ücreti
    int UyeSayisi,
    int EvcilHayvanSayisi,
    int VeterinerSayisi);

public record KlinikRaporDto(
    int KlinikId,
    string KlinikAdi,
    int RandevuSayisi,
    int TamamlananSayisi,
    decimal Ciro,
    string? EnCokTercihEdilenHizmet);

public record HizmetRaporDto(
    int HizmetId,
    string HizmetAdi,
    string KlinikAdi,
    int RandevuSayisi,
    int TamamlananSayisi,
    decimal Ciro);

public record VeterinerRaporDto(
    int VeterinerId,
    string AdSoyad,
    string KlinikAdi,
    int Toplam,
    int Bekleyen,
    int Onayli,
    int Tamamlanan,
    int Reddedilen,
    int IptalEdilen,
    double OnayOraniYuzde,   // Karar verilen randevuların yüzde kaçının kabul edildiği
    decimal Ciro);

public record AylikRaporDto(
    int Yil,
    int Ay,
    string AyAdi,
    int RandevuSayisi,
    int TamamlananSayisi,
    decimal Ciro);