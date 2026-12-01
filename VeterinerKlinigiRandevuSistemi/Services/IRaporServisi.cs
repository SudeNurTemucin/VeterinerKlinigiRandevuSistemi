using VeterinerKlinigiRandevuSistemi.Dtos;

namespace VeterinerKlinigiRandevuSistemi.Services;

// Adım 11: Rapor sorguları. API (RaporlarController) ve Adım 12'deki MCP aracı aynı servisi kullanacak.
// Tarih filtresi isteğe bağlı: ikisi de boşsa tüm zamanlar.
public interface IRaporServisi
{
    Task<GenelOzetDto> GenelOzetAsync(DateOnly? baslangic, DateOnly? bitis);

    Task<List<KlinikRaporDto>> KlinikRaporuAsync(DateOnly? baslangic, DateOnly? bitis);

    Task<List<HizmetRaporDto>> EnCokTercihEdilenHizmetlerAsync(DateOnly? baslangic, DateOnly? bitis, int? klinikId, int adet);

    Task<List<VeterinerRaporDto>> VeterinerPerformansiAsync(DateOnly? baslangic, DateOnly? bitis);

    Task<List<AylikRaporDto>> AylikRaporAsync(int yil);
}
