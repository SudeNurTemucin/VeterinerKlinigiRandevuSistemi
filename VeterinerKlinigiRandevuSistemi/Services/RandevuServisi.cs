using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Data;
using VeterinerKlinigiRandevuSistemi.Models;

namespace VeterinerKlinigiRandevuSistemi.Services;

public class RandevuServisi : IRandevuServisi
{
    public const int SaatAraligiDakika = 30;     //Müsait saatler 30 dakikada bir listelenir
    public const int EnFazlaGunSonrasi = 60;     //En fazla 60 gün sonrasına randevu alınabilir

    private readonly UygulamaDbContext _db;

    public RandevuServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    //Müsait Saatler
    public async Task<List<TimeOnly>> MusaitSaatleriGetirAsync(int veterinerId, int hizmetId, DateOnly tarih)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Now);
        if (tarih < bugun || tarih > bugun.AddDays(EnFazlaGunSonrasi))
        {
            return new List<TimeOnly>();
        }

        // Veteriner bu hizmeti veriyor mu?
        var hizmet = await _db.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId && h.Veterinerler.Any(v => v.Id == veterinerId));
        if (hizmet is null)
        {
            return new List<TimeOnly>();
        }

        // O günün çalışma aralıkları
        var calismaAraliklari = await _db.MusaitlikSaatleri
            .AsNoTracking()
            .Where(m => m.VeterinerId == veterinerId && m.Gun == tarih.DayOfWeek)
            .ToListAsync();
        if (calismaAraliklari.Count == 0)
        {
            return new List<TimeOnly>();
        }

        // O gün veterinerin dolu  randevuları
        var gunBaslangici = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBaslangici.AddDays(1);
        var doluAraliklar = await _db.Randevular
            .AsNoTracking()
            .Where(r => r.VeterinerId == veterinerId
                     && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
                     && r.BaslangicZamani < gunSonu
                     && r.BitisZamani > gunBaslangici)
            .Select(r => new { r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();

        var sure = TimeSpan.FromMinutes(hizmet.SureDakika);
        var simdi = DateTime.Now;
        var musaitSaatler = new List<TimeOnly>();

        foreach (var aralik in calismaAraliklari.OrderBy(a => a.BaslangicSaati))
        {
            var aralikSonu = tarih.ToDateTime(aralik.BitisSaati);

            // Aralığın başından itibaren 30'ar dakika ilerle; hizmet aralık bitmeden sığmalı
            for (var aday = tarih.ToDateTime(aralik.BaslangicSaati); aday + sure <= aralikSonu; aday = aday.AddMinutes(SaatAraligiDakika))
            {
                if (aday <= simdi)
                {
                    continue; //Geçmiş saat
                }

                var adayBitis = aday + sure;

                //Çakışma Formülü: A.Bas < B.Bit ve B.Bas < A.Bit
                bool dolu = doluAraliklar.Any(r => aday < r.BitisZamani && r.BaslangicZamani < adayBitis);
                if (!dolu)
                {
                    musaitSaatler.Add(TimeOnly.FromDateTime(aday));
                }
            }
        }

        return musaitSaatler;
    }

    //Randevu Oluşturma
    public async Task<RandevuSonucu> RandevuOlusturAsync(RandevuTalebi talep)
    {
        //Hayvan bu kullanıcının mı?
        var hayvan = await _db.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == talep.EvcilHayvanId && h.SahipId == talep.KullaniciId);
        if (hayvan is null)
        {
            return RandevuSonucu.Bulunamadi("Evcil hayvan bulunamadı.");
        }

        //Veteriner bu hizmeti veriyor mu?
        var hizmet = await _db.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == talep.HizmetId && h.Veterinerler.Any(v => v.Id == talep.VeterinerId));
        if (hizmet is null)
        {
            return RandevuSonucu.Hata("Seçilen veteriner bu hizmeti vermiyor.");
        }

        var baslangic = talep.Baslangic;
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

        //Zaman kuralları
        if (baslangic <= DateTime.Now)
        {
            return RandevuSonucu.Hata("Geçmiş bir zamana randevu alınamaz.");
        }
        if (baslangic.Date > DateTime.Today.AddDays(EnFazlaGunSonrasi))
        {
            return RandevuSonucu.Hata($"En fazla {EnFazlaGunSonrasi} gün sonrasına randevu alınabilir.");
        }

        //Veterinerin o günkü çalışma saatleri içinde mi?
        var basSaat = TimeOnly.FromDateTime(baslangic);
        var bitSaat = TimeOnly.FromDateTime(bitis);
        var gununAraliklari = await _db.MusaitlikSaatleri
            .AsNoTracking()
            .Where(m => m.VeterinerId == talep.VeterinerId && m.Gun == baslangic.DayOfWeek)
            .ToListAsync();
        var aralik = gununAraliklari.FirstOrDefault(m => m.BaslangicSaati <= basSaat && bitSaat <= m.BitisSaati);
        bool mesaide = bitis.Date == baslangic.Date && aralik is not null;
        if (!mesaide)
        {
            return RandevuSonucu.Hata("Seçilen saat veterinerin çalışma saatleri dışında.");
        }

        if ((basSaat - aralik!.BaslangicSaati).TotalMinutes % SaatAraligiDakika != 0)
        {
            return RandevuSonucu.Hata($"Randevular {SaatAraligiDakika} dakikalık aralıklarla başlar. Lütfen müsait saatlerden birini seçin.");
        }

        //Çakışma kontrolü.
        await using var islem = await _db.Database.BeginTransactionAsync();

        bool veterinerDolu = await _db.Randevular.AnyAsync(r =>
            r.VeterinerId == talep.VeterinerId
            && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
            && r.BaslangicZamani < bitis
            && baslangic < r.BitisZamani);
        if (veterinerDolu)
        {
            return RandevuSonucu.Cakisma("Bu saat dolu. Lütfen başka bir saat seçin.");
        }

        bool hayvaninBaskaRandevusuVar = await _db.Randevular.AnyAsync(r =>
            r.EvcilHayvanId == talep.EvcilHayvanId
            && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
            && r.BaslangicZamani < bitis
            && baslangic < r.BitisZamani);
        if (hayvaninBaskaRandevusuVar)
        {
            return RandevuSonucu.Cakisma($"{hayvan.Ad} için bu saatlerde başka bir randevu var.");
        }

        var randevu = new Randevu
        {
            EvcilHayvanId = hayvan.Id,
            VeterinerId = talep.VeterinerId,
            HizmetId = hizmet.Id,
            BaslangicZamani = baslangic,
            BitisZamani = bitis,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            Aciklama = string.IsNullOrWhiteSpace(talep.Aciklama) ? null : talep.Aciklama.Trim()
        };

        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        await islem.CommitAsync();

        return RandevuSonucu.Tamam(
            $"{hayvan.Ad} için {baslangic:dd.MM.yyyy HH:mm} randevusu oluşturuldu. Veteriner onayı bekleniyor.",
            randevu.Id);
    }

    public async Task<RandevuSonucu> RandevuIptalEtAsync(string kullaniciId, int randevuId)
    {
        var randevu = await _db.Randevular
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == kullaniciId);
        if (randevu is null)
        {
            return RandevuSonucu.Bulunamadi("Randevu bulunamadı.");
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
        {
            return RandevuSonucu.Cakisma("Sadece bekleyen veya onaylanmış randevular iptal edilebilir.");
        }
        if (randevu.BaslangicZamani <= DateTime.Now)
        {
            return RandevuSonucu.Cakisma("Başlamış veya geçmiş bir randevu iptal edilemez.");
        }

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await _db.SaveChangesAsync();

        return RandevuSonucu.Tamam("Randevu iptal edildi.", randevu.Id);
    }

    public async Task<List<RandevuOzeti>> KullanicininRandevulariAsync(string kullaniciId)
    {
        return await _db.Randevular
            .AsNoTracking()
            .Where(r => r.EvcilHayvan!.SahipId == kullaniciId)
            .OrderByDescending(r => r.BaslangicZamani)
            .Select(OzetSecici)
            .ToListAsync();
    }

    public Task<RandevuDetayi?> KullanicininRandevuDetayiAsync(string kullaniciId, int randevuId)
    {
        var kaynak = _db.Randevular.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
        return DetayGetirAsync(kaynak, randevuId);
    }


    // IDOR Koruması: Veterinerin göreceği her şey bu sorgudan başlar.
    private IQueryable<Randevu> VeterinerinRandevuSorgusu(string veterinerKullaniciId) =>
        _db.Randevular.Where(r => r.Veteriner!.KullaniciId == veterinerKullaniciId);

    public async Task<List<RandevuOzeti>> VeterinerinRandevulariAsync(string veterinerKullaniciId)
    {
        return await VeterinerinRandevuSorgusu(veterinerKullaniciId)
            .AsNoTracking()
            .OrderBy(r => r.BaslangicZamani)
            .Select(OzetSecici)
            .ToListAsync();
    }

    public Task<RandevuDetayi?> VeterinerinRandevuDetayiAsync(string veterinerKullaniciId, int randevuId)
    {
        return DetayGetirAsync(VeterinerinRandevuSorgusu(veterinerKullaniciId), randevuId);
    }

    public Task<RandevuSonucu> RandevuOnaylaAsync(string veterinerKullaniciId, int randevuId)
        => BekleyeniSonuclandirAsync(veterinerKullaniciId, randevuId, RandevuDurumu.Onaylandi, "Randevu onaylandı.");

    public Task<RandevuSonucu> RandevuReddetAsync(string veterinerKullaniciId, int randevuId)
        => BekleyeniSonuclandirAsync(veterinerKullaniciId, randevuId, RandevuDurumu.Reddedildi, "Randevu reddedildi. Saat tekrar boşa çıktı.");

    private async Task<RandevuSonucu> BekleyeniSonuclandirAsync(
        string veterinerKullaniciId, int randevuId, RandevuDurumu yeniDurum, string basariMesaji)
    {
        var randevu = await VeterinerinRandevuSorgusu(veterinerKullaniciId)
            .FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null)
        {
            return RandevuSonucu.Bulunamadi("Randevu bulunamadı.");
        }

        //Sadece "Bekliyor" -> "Onaylandı" / "Reddedildi" geçişine izin var.
        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return RandevuSonucu.Cakisma("Sadece onay bekleyen randevular onaylanabilir veya reddedilebilir.");
        }
        if (randevu.BaslangicZamani <= DateTime.Now)
        {
            return RandevuSonucu.Cakisma("Saati geçmiş bir randevunun durumu değiştirilemez.");
        }

        randevu.Durum = yeniDurum;
        await _db.SaveChangesAsync();
        return RandevuSonucu.Tamam(basariMesaji, randevu.Id);
    }

    public async Task<RandevuSonucu> MuayeneNotuKaydetAsync(string veterinerKullaniciId, int randevuId, MuayeneNotuTalebi not)
    {
        var randevu = await VeterinerinRandevuSorgusu(veterinerKullaniciId)
            .Include(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null)
        {
            return RandevuSonucu.Bulunamadi("Randevu bulunamadı.");
        }

        if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
        {
            return RandevuSonucu.Cakisma("Muayene notu sadece onaylanmış randevulara yazılabilir.");
        }
        if (randevu.Durum == RandevuDurumu.Onaylandi && randevu.BaslangicZamani.Date > DateTime.Today)
        {
            return RandevuSonucu.Cakisma("Randevu günü gelmeden muayene notu yazılamaz.");
        }
        if (string.IsNullOrWhiteSpace(not.Teshis))
        {
            return RandevuSonucu.Hata("Teşhis zorunludur.");
        }

        bool yeniKayit = randevu.MuayeneNotu is null;
        if (yeniKayit)
        {
            randevu.MuayeneNotu = new MuayeneNotu();
        }

        randevu.MuayeneNotu!.Teshis = not.Teshis.Trim();
        randevu.MuayeneNotu.Tedavi = BosIseNull(not.Tedavi);
        randevu.MuayeneNotu.Notlar = BosIseNull(not.Notlar);
        randevu.Durum = RandevuDurumu.Tamamlandi;

        await _db.SaveChangesAsync();

        return RandevuSonucu.Tamam(
            yeniKayit ? "Muayene notu kaydedildi, randevu tamamlandı." : "Muayene notu güncellendi.",
            randevu.Id);
    }

    private static readonly Expression<Func<Randevu, RandevuOzeti>> OzetSecici = r => new RandevuOzeti
    {
        Id = r.Id,
        HayvanAdi = r.EvcilHayvan!.Ad,
        HayvanTuru = r.EvcilHayvan.Tur,
        SahipAdi = r.EvcilHayvan.Sahip!.Ad + " " + r.EvcilHayvan.Sahip.Soyad,
        VeterinerAdi = "Dr. " + r.Veteriner!.Ad + " " + r.Veteriner.Soyad,
        KlinikAdi = r.Veteriner.Klinik!.Ad,
        HizmetAdi = r.Hizmet!.Ad,
        Baslangic = r.BaslangicZamani,
        Bitis = r.BitisZamani,
        Ucret = r.Ucret,
        Durum = r.Durum,
        Aciklama = r.Aciklama,
        MuayeneNotuVar = r.MuayeneNotu != null
    };

    private async Task<RandevuDetayi?> DetayGetirAsync(IQueryable<Randevu> kaynak, int randevuId)
    {
        var detay = await kaynak
            .AsNoTracking()
            .Where(r => r.Id == randevuId)
            .Select(r => new RandevuDetayi
            {
                Id = r.Id,
                EvcilHayvanId = r.EvcilHayvanId,
                HayvanAdi = r.EvcilHayvan!.Ad,
                HayvanTuru = r.EvcilHayvan.Tur,
                HayvanIrki = r.EvcilHayvan.Irk,
                HayvanDogumTarihi = r.EvcilHayvan.DogumTarihi,
                HayvanKilo = r.EvcilHayvan.Kilo,
                SahipAdi = r.EvcilHayvan.Sahip!.Ad + " " + r.EvcilHayvan.Sahip.Soyad,
                SahipEposta = r.EvcilHayvan.Sahip.Email,
                SahipTelefon = r.EvcilHayvan.Sahip.PhoneNumber,
                VeterinerAdi = "Dr. " + r.Veteriner!.Ad + " " + r.Veteriner.Soyad,
                KlinikAdi = r.Veteriner.Klinik!.Ad,
                HizmetAdi = r.Hizmet!.Ad,
                Baslangic = r.BaslangicZamani,
                Bitis = r.BitisZamani,
                Ucret = r.Ucret,
                Durum = r.Durum,
                Aciklama = r.Aciklama,
                MuayeneNotuVar = r.MuayeneNotu != null,
                Teshis = r.MuayeneNotu != null ? r.MuayeneNotu.Teshis : null,
                Tedavi = r.MuayeneNotu != null ? r.MuayeneNotu.Tedavi : null,
                Notlar = r.MuayeneNotu != null ? r.MuayeneNotu.Notlar : null,
                MuayeneZamani = r.MuayeneNotu != null ? (DateTime?)r.MuayeneNotu.OlusturulmaZamani : null
            })
            .FirstOrDefaultAsync();

        if (detay is null)
        {
            return null;
        }

        detay.GecmisMuayeneler = await _db.MuayeneNotlari
            .AsNoTracking()
            .Where(m => m.Randevu!.EvcilHayvanId == detay.EvcilHayvanId && m.RandevuId != randevuId)
            .OrderByDescending(m => m.Randevu!.BaslangicZamani)
            .Select(m => new GecmisMuayene
            {
                Tarih = m.Randevu!.BaslangicZamani,
                VeterinerAdi = "Dr. " + m.Randevu.Veteriner!.Ad + " " + m.Randevu.Veteriner.Soyad,
                HizmetAdi = m.Randevu.Hizmet!.Ad,
                Teshis = m.Teshis,
                Tedavi = m.Tedavi
            })
            .ToListAsync();

        return detay;
    }

    private static string? BosIseNull(string? metin) =>
        string.IsNullOrWhiteSpace(metin) ? null : metin.Trim();
}