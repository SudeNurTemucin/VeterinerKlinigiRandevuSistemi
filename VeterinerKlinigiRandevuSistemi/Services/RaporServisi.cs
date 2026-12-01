using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Dtos;
using VeterinerKlinigiRandevuSistemi.Models;

namespace VeterinerKlinigiRandevuSistemi.Services;

//LINQ ile raporlar.
//Sayma işleri veritabanında yapılır. Para toplamları için sadece anahtar, ücret ikilileri belleğe çekilir, Sum C#'ta yapılır.
public class RaporServisi : IRaporServisi
{
    private readonly UygulamaDbContext _db;

    public RaporServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    // Tüm raporların ortak başlangıç noktası: tarih aralığına göre filtrelenmiş randevular.
    private IQueryable<Randevu> FiltreliRandevular(DateOnly? baslangic, DateOnly? bitis)
    {
        var sorgu = _db.Randevular.AsNoTracking();

        if (baslangic is not null)
        {
            var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
        }
        if (bitis is not null)
        {
            var bit = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue); // bitiş günü dahil olsun diye 1 gün ekle
            sorgu = sorgu.Where(r => r.BaslangicZamani < bit);
        }

        return sorgu;
    }

    public async Task<GenelOzetDto> GenelOzetAsync(DateOnly? baslangic, DateOnly? bitis)
    {
        var sorgu = FiltreliRandevular(baslangic, bitis);

        var durumSayilari = await sorgu
            .GroupBy(r => r.Durum)
            .Select(g => new { Durum = g.Key, Sayi = g.Count() })
            .ToListAsync();

        var ucretler = await sorgu
            .Where(r => r.Durum == RandevuDurumu.Tamamlandi
                     || r.Durum == RandevuDurumu.Bekliyor
                     || r.Durum == RandevuDurumu.Onaylandi)
            .Select(r => new { r.Durum, r.Ucret })
            .ToListAsync();

        // Üye sayısı: Identity tabloları üzerinden 
        var uyeSayisi = await _db.UserRoles
            .CountAsync(ur => _db.Roles.Any(rol => rol.Id == ur.RoleId && rol.Name == Roller.Uye));

        return new GenelOzetDto(
            baslangic,
            bitis,
            ToplamRandevu: durumSayilari.Sum(d => d.Sayi),
            // Her durum listede olsun diye Enum üzerinden sözlük oluştur, yoksa 0
            DurumaGoreSayilar: Enum.GetValues<RandevuDurumu>().ToDictionary(
                durum => durum.ToString(),
                durum => durumSayilari.FirstOrDefault(d => d.Durum == durum)?.Sayi ?? 0),
            Ciro: ucretler.Where(u => u.Durum == RandevuDurumu.Tamamlandi).Sum(u => u.Ucret),
            BeklenenGelir: ucretler.Where(u => u.Durum != RandevuDurumu.Tamamlandi).Sum(u => u.Ucret),
            UyeSayisi: uyeSayisi,
            EvcilHayvanSayisi: await _db.EvcilHayvanlar.CountAsync(),
            VeterinerSayisi: await _db.Veterinerler.CountAsync());
    }

    public async Task<List<KlinikRaporDto>> KlinikRaporuAsync(DateOnly? baslangic, DateOnly? bitis)
    {
        var sorgu = FiltreliRandevular(baslangic, bitis);
        var sayilar = await sorgu
            .Select(r => new { KlinikId = r.Veteriner!.KlinikId, r.Durum })
            .GroupBy(x => x.KlinikId)
            .Select(g => new
            {
                KlinikId = g.Key,
                Toplam = g.Count(),
                Tamamlanan = g.Count(x => x.Durum == RandevuDurumu.Tamamlandi)
            })
            .ToListAsync();

        var hizmetSayilari = await sorgu
            .Select(r => new { KlinikId = r.Veteriner!.KlinikId, HizmetAdi = r.Hizmet!.Ad })
            .GroupBy(x => new { x.KlinikId, x.HizmetAdi })
            .Select(g => new { g.Key.KlinikId, g.Key.HizmetAdi, Sayi = g.Count() })
            .ToListAsync();

        var ciroSatirlari = await sorgu
            .Where(r => r.Durum == RandevuDurumu.Tamamlandi)
            .Select(r => new { KlinikId = r.Veteriner!.KlinikId, r.Ucret })
            .ToListAsync();

        // Hiç randevusu olmayan klinikler de raporda 0 ile görünsün diye kliniklerden başlanır.
        var klinikler = await _db.Klinikler
            .AsNoTracking()
            .OrderBy(k => k.Ad)
            .Select(k => new { k.Id, k.Ad })
            .ToListAsync();


        return klinikler
            .Select(k =>
            {
                var sayi = sayilar.FirstOrDefault(s => s.KlinikId == k.Id);
                return new KlinikRaporDto(
                    k.Id,
                    k.Ad,
                    RandevuSayisi: sayi?.Toplam ?? 0,
                    TamamlananSayisi: sayi?.Tamamlanan ?? 0,
                    Ciro: ciroSatirlari.Where(c => c.KlinikId == k.Id).Sum(c => c.Ucret),
                    EnCokTercihEdilenHizmet: hizmetSayilari
                        .Where(h => h.KlinikId == k.Id)
                        .OrderByDescending(h => h.Sayi)
                        .Select(h => h.HizmetAdi)
                        .FirstOrDefault());
            })
            .OrderByDescending(k => k.RandevuSayisi)
            .ToList();
    }

    public async Task<List<HizmetRaporDto>> EnCokTercihEdilenHizmetlerAsync(
        DateOnly? baslangic, DateOnly? bitis, int? klinikId, int adet)
    {
        var sorgu = FiltreliRandevular(baslangic, bitis);
        if (klinikId is not null)
        {
            sorgu = sorgu.Where(r => r.Hizmet!.KlinikId == klinikId);
        }

        var enCoklar = await sorgu
            .GroupBy(r => r.HizmetId)
            .Select(g => new
            {
                HizmetId = g.Key,
                Sayi = g.Count(),
                Tamamlanan = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi)
            })
            .OrderByDescending(x => x.Sayi)
            .Take(adet)
            .ToListAsync();

        var idler = enCoklar.Select(x => x.HizmetId).ToList();

        var hizmetBilgileri = await _db.Hizmetler
            .AsNoTracking()
            .Where(h => idler.Contains(h.Id))
            .Select(h => new { h.Id, h.Ad, KlinikAdi = h.Klinik!.Ad })
            .ToListAsync();

        var ciroSatirlari = await sorgu
            .Where(r => r.Durum == RandevuDurumu.Tamamlandi && idler.Contains(r.HizmetId))
            .Select(r => new { r.HizmetId, r.Ucret })
            .ToListAsync();

        return enCoklar
            .Join(hizmetBilgileri,
                  sayi => sayi.HizmetId,
                  hizmet => hizmet.Id,
                  (sayi, hizmet) => new HizmetRaporDto(
                      hizmet.Id,
                      hizmet.Ad,
                      hizmet.KlinikAdi,
                      sayi.Sayi,
                      sayi.Tamamlanan,
                      ciroSatirlari.Where(c => c.HizmetId == hizmet.Id).Sum(c => c.Ucret)))
            .ToList();
    }

    public async Task<List<VeterinerRaporDto>> VeterinerPerformansiAsync(DateOnly? baslangic, DateOnly? bitis)
    {
        var sorgu = FiltreliRandevular(baslangic, bitis);

        var sayilar = await sorgu
            .GroupBy(r => r.VeterinerId)
            .Select(g => new
            {
                VeterinerId = g.Key,
                Toplam = g.Count(),
                Bekleyen = g.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                Onayli = g.Count(r => r.Durum == RandevuDurumu.Onaylandi),
                Tamamlanan = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                Reddedilen = g.Count(r => r.Durum == RandevuDurumu.Reddedildi),
                IptalEdilen = g.Count(r => r.Durum == RandevuDurumu.IptalEdildi)
            })
            .ToListAsync();

        var ciroSatirlari = await sorgu
            .Where(r => r.Durum == RandevuDurumu.Tamamlandi)
            .Select(r => new { r.VeterinerId, r.Ucret })
            .ToListAsync();

        var veterinerler = await _db.Veterinerler
            .AsNoTracking()
            .Select(v => new { v.Id, v.Ad, v.Soyad, KlinikAdi = v.Klinik!.Ad })
            .ToListAsync();

        return veterinerler
            .Select(v =>
            {
                var s = sayilar.FirstOrDefault(x => x.VeterinerId == v.Id);
                int onayli = s?.Onayli ?? 0, tamamlanan = s?.Tamamlanan ?? 0, reddedilen = s?.Reddedilen ?? 0;

                // Onay oranı: veterinerin karar verdiği randevuların yüzde kaçını kabul ettiği.
                // Bekleyenler ve üyenin iptal ettikleri hesaba katılmaz.
                int kararVerilen = onayli + tamamlanan + reddedilen;
                double onayOrani = kararVerilen == 0 ? 0 : Math.Round(100.0 * (onayli + tamamlanan) / kararVerilen, 1);

                return new VeterinerRaporDto(
                    v.Id,
                    $"Dr. {v.Ad} {v.Soyad}",
                    v.KlinikAdi,
                    Toplam: s?.Toplam ?? 0,
                    Bekleyen: s?.Bekleyen ?? 0,
                    Onayli: onayli,
                    Tamamlanan: tamamlanan,
                    Reddedilen: reddedilen,
                    IptalEdilen: s?.IptalEdilen ?? 0,
                    OnayOraniYuzde: onayOrani,
                    Ciro: ciroSatirlari.Where(c => c.VeterinerId == v.Id).Sum(c => c.Ucret));
            })
            .OrderByDescending(v => v.Tamamlanan)
            .ThenBy(v => v.AdSoyad)
            .ToList();
    }

    public async Task<List<AylikRaporDto>> AylikRaporAsync(int yil)
    {
        var sorgu = FiltreliRandevular(new DateOnly(yil, 1, 1), new DateOnly(yil, 12, 31));

        var sayilar = await sorgu
            .Select(r => new { Ay = r.BaslangicZamani.Month, r.Durum })
            .GroupBy(x => x.Ay)
            .Select(g => new
            {
                Ay = g.Key,
                Toplam = g.Count(),
                Tamamlanan = g.Count(x => x.Durum == RandevuDurumu.Tamamlandi)
            })
            .ToListAsync();

        var ciroSatirlari = await sorgu
            .Where(r => r.Durum == RandevuDurumu.Tamamlandi)
            .Select(r => new { Ay = r.BaslangicZamani.Month, r.Ucret })
            .ToListAsync();

        var turkce = new CultureInfo("tr-TR");

        return Enumerable.Range(1, 12)
            .Select(ay =>
            {
                var s = sayilar.FirstOrDefault(x => x.Ay == ay);
                return new AylikRaporDto(
                    yil,
                    ay,
                    turkce.DateTimeFormat.GetMonthName(ay),
                    s?.Toplam ?? 0,
                    s?.Tamamlanan ?? 0,
                    ciroSatirlari.Where(c => c.Ay == ay).Sum(c => c.Ucret));
            })
            .ToList();
    }
}