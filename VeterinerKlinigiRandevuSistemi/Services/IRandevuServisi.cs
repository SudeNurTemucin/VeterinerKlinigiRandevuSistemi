namespace VeterinerKlinigiRandevuSistemi.Services;

// Controller'lar (MVC), API controller'ları ve MCP araçları kuralları kendileri yazmaz, bu servisi çağırır.
public interface IRandevuServisi
{
    //Veterinerin ve evcil hayvanın müsait olduğu saatleri getirir. Randevu alırken kullanılır.
    Task<List<TimeOnly>> MusaitSaatleriGetirAsync(int veterinerId, int hizmetId, DateOnly tarih);

    Task<RandevuSonucu> RandevuOlusturAsync(RandevuTalebi talep);

    Task<RandevuSonucu> RandevuIptalEtAsync(string kullaniciId, int randevuId);

    Task<List<RandevuOzeti>> KullanicininRandevulariAsync(string kullaniciId);

    //Üye kendi randevusunun ayrıntısını görür
    Task<RandevuDetayi?> KullanicininRandevuDetayiAsync(string kullaniciId, int randevuId);

    Task<List<RandevuOzeti>> VeterinerinRandevulariAsync(string veterinerKullaniciId);

    Task<RandevuDetayi?> VeterinerinRandevuDetayiAsync(string veterinerKullaniciId, int randevuId);

    Task<RandevuSonucu> RandevuOnaylaAsync(string veterinerKullaniciId, int randevuId);

    Task<RandevuSonucu> RandevuReddetAsync(string veterinerKullaniciId, int randevuId);

    // Muayene notunu kaydeder ve randevuyu "Tamamlandı" yapar
    Task<RandevuSonucu> MuayeneNotuKaydetAsync(string veterinerKullaniciId, int randevuId, MuayeneNotuTalebi not);
}