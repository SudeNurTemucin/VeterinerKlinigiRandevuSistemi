# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** B241210108
- **Ad Soyad:** SUDE NUR TEMUÇİN
- **Ders Grubu:** 1/A
- **GitHub:** https://github.com/SudeNurTemucin/VeterinerKlinigiRandevuSistemi

---

## İçindekiler

1. [Proje Hakkında](#1-proje-hakkında)
2. [Kullanılan Teknolojiler](#2-kullanılan-teknolojiler)
3. [Proje Yapısı ve Mimari](#3-proje-yapısı-ve-mimari)
4. [Veritabanı Modeli (ER Diyagramı)](#4-veritabanı-modeli-er-diyagramı)
5. [Güvenlik ve Yetkilendirme](#5-güvenlik-ve-yetkilendirme)
6. [Ekran Görüntüleri](#6-ekran-görüntüleri)
7. [REST API](#7-rest-api)
8. [MCP Sunucusu](#8-mcp-sunucusu)
9. [Kurulum ve Çalıştırma](#9-kurulum-ve-çalıştırma)

---

## 1. Proje Hakkında

ASP.NET Core MVC (.NET 10) ile geliştirilen; birden fazla veteriner kliniğinin, veteriner hekimlerin, evcil hayvan sahiplerinin ve randevuların yönetildiği bir web uygulamasıdır.

Evcil hayvan sahibi sisteme üye olur, hayvanlarını ve aşı kayıtlarını ekler, istediği kliniğin hizmetlerinden birini seçerek veterinerin boş saatlerinden birine randevu alır. Veteriner randevuyu onaylar veya reddeder, muayeneden sonra teşhis ve tedavi notu girer. Hayvan sahibi bu notu kendi ekranında görür. Yönetici (Admin) klinikleri, hizmetleri, veterinerleri ve çalışma saatlerini yönetir, raporları inceler.

Aynı iş kuralları üç farklı yoldan kullanılabilir:

- **Web arayüzü (MVC):** Tarayıcıdan kullanım
- **REST API:** Başka uygulamaların (ör. mobil uygulama) veri alışverişi
- **MCP sunucusu:** Yapay zekâ asistanlarının (ör. GitHub Copilot) sistemi araç olarak kullanması

### Roller ve yapabilecekleri

| Rol | Yapabilecekleri |
|---|---|
| **Ziyaretçi** | Ana sayfada klinikleri, hizmetleri, ücretleri ve veterinerleri görür; üye olur. |
| **Üye** (hayvan sahibi) | Evcil hayvan ekler/düzenler/siler (fotoğraf dahil), aşı kayıtlarını ve aşı takvimini tutar, randevu alır ve iptal eder, muayene notlarını görür, MCP anahtarı oluşturur. |
| **Veteriner** | Kendisine gelen randevuları görür, onaylar veya reddeder, muayene notu yazar, hayvanın önceki muayene geçmişini görür. |
| **Admin** | Klinik, hizmet, uzmanlık alanı ve veteriner kayıtlarını yönetir; veterinerin çalışma saatlerini ve verdiği hizmetleri belirler; rapor API'sini kullanır. |

### Temel iş kuralları

- Randevu sadece veterinerin **çalışma saatleri** içinde alınabilir; boş saatler **30 dakikalık** aralıklarla listelenir ve hizmetin süresi kadar yer kaplar.
- Aynı veterinere **çakışan** randevu verilemez; aynı hayvan için aynı saatlerde ikinci randevu alınamaz.
- Veteriner sadece **verdiği hizmetler** için seçilebilir; geçmiş bir saate veya **60 günden** sonrasına randevu alınamaz.
- Randevu durumu: `Bekliyor → Onaylandı / Reddedildi`, `Onaylandı → Tamamlandı`. Üye, başlamamış randevusunu iptal edebilir (`İptal Edildi`).
- Muayene notu yazıldığında randevu **Tamamlandı** olur.
- Randevu ücreti, randevu anındaki hizmet fiyatından **kopyalanır**; hizmetin fiyatı sonradan değişse bile eski randevunun ücreti değişmez.
- Randevu geçmişi olan evcil hayvan silinemez.

---

## 2. Kullanılan Teknolojiler

| Alan | Teknoloji |
|---|---|
| Çatı | ASP.NET Core MVC (.NET 10) |
| Veritabanı | SQLite, Entity Framework Core 10 (Code First, Migrations) |
| Kimlik ve yetki | ASP.NET Core Identity (roller: Admin, Veteriner, Uye) |
| API | ASP.NET Core Web API, DTO'lar, ProblemDetails (RFC 7807) |
| API dokümanı | Microsoft.AspNetCore.OpenApi + Scalar (`/scalar`) |
| MCP | ModelContextProtocol.AspNetCore (HTTP taşıma, `/mcp`) |
| Arayüz | Bootstrap 5, HTML5, CSS3, JavaScript, jQuery, jQuery Validation |
| Geliştirme ortamı | Visual Studio 2026, Git / GitHub |

---

## 3. Proje Yapısı ve Mimari

```
VeterinerKlinigiRandevuSistemi/
├── Areas/Admin/          Yönetici paneli (Klinik, Hizmet, Veteriner, Uzmanlık CRUD)
├── Controllers/          MVC controller'ları (Hesap, EvcilHayvan, AsiKaydi, Randevu, VeterinerPaneli, McpAnahtari, Home)
│   └── Api/              REST API controller'ları (Klinikler, EvcilHayvanlar, Randevular, Raporlar)
├── Data/                 UygulamaDbContext ve başlangıç verisi (roller + admin)
├── Dtos/                 API'nin aldığı ve döndürdüğü veri modelleri
├── Guvenlik/             MCP erişim anahtarı doğrulama
├── Mcp/                  MCP araçları
├── Migrations/           EF Core migration dosyaları
├── Models/               Veritabanı varlıkları (entity)
├── Services/             İş kuralları (RandevuServisi, RaporServisi)
├── ViewModels/           Form ve sayfa modelleri
├── Views/                Razor görünümleri
├── Yardimcilar/          Yardımcı sınıflar (Türkçe Identity mesajları, dosya yükleme ayarları vb.)
└── wwwroot/              CSS, JavaScript, kütüphaneler
```

### Tek iş katmanı

Randevu kuralları (çakışma, çalışma saati, durum geçişleri, sahiplik kontrolü) **sadece bir yerde**, `Services/RandevuServisi.cs` içinde yazılıdır. MVC controller'ları, API controller'ları ve MCP araçları bu servisi çağırır. Böylece bir kural değiştiğinde üç kanal da aynı anda güncellenmiş olur.

```mermaid
flowchart LR
    T[Tarayıcı] --> MVC["MVC Controller'ları"]
    U[Mobil / harici uygulama] --> API[REST API<br/>/api/...]
    A[Yapay zekâ asistanı] --> MCP[MCP sunucusu<br/>/mcp]
    MVC --> S[IRandevuServisi<br/>RandevuServisi]
    API --> S
    MCP --> S
    S --> DB[(UygulamaDbContext<br/>SQLite)]
```

---

## 4. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    Kullanici ||--o{ EvcilHayvan : "sahibidir"
    Kullanici |o--o| Veteriner : "giris hesabi"
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "calistirir"
    Veteriner }o--o{ Hizmet : "VeterinerHizmetleri"
    Veteriner }o--o{ UzmanlikAlani : "VeterinerUzmanliklari"
    Veteriner ||--o{ MusaitlikSaati : "calisma saatleri"
    EvcilHayvan ||--o{ AsiKaydi : "asilari"
    EvcilHayvan ||--o{ Randevu : "alir"
    Veteriner ||--o{ Randevu : "karsilar"
    Hizmet ||--o{ Randevu : "icin"
    Randevu ||--o| MuayeneNotu : "sonucu"

    Kullanici {
        string Id PK "AspNetUsers (IdentityUser)"
        string Ad
        string Soyad
        string Email
        string PhoneNumber
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }
    UzmanlikAlani {
        int Id PK
        string Ad
    }
    Veteriner {
        int Id PK
        string Ad
        string Soyad
        int KlinikId FK
        string KullaniciId FK
    }
    MusaitlikSaati {
        int Id PK
        int VeterinerId FK
        int Gun "DayOfWeek"
        time BaslangicSaati
        time BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapilmaTarihi
        date SonrakiDozTarihi
        string Notlar
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicZamani
        datetime BitisZamani
        decimal Ucret
        int Durum "RandevuDurumu"
        string Aciklama
        datetime OlusturulmaZamani
    }
    MuayeneNotu {
        int Id PK
        int RandevuId FK
        string Teshis
        string Tedavi
        string Notlar
        datetime OlusturulmaZamani
    }
```

### Tablolar

| Tablo | Açıklama |
|---|---|
| **AspNetUsers** (`Kullanici`) | Identity'nin kullanıcı tablosu; `Ad` ve `Soyad` alanlarıyla genişletildi. Üye, veteriner ve admin hesapları burada. Roller `AspNetRoles` / `AspNetUserRoles` tablolarında. |
| **Klinikler** | Klinik adı, adresi, telefonu, açılış ve kapanış saati. |
| **Hizmetler** | Kliniğe ait hizmet (muayene, aşı, röntgen...), süresi (dakika) ve ücreti. |
| **UzmanlikAlanlari** | Veterinerlerin uzmanlıkları (ör. cerrahi, dermatoloji). |
| **Veterinerler** | Bir kliniğe bağlı veteriner hekim; `KullaniciId` ile sisteme giriş yaptığı hesaba bağlanır (1-1). |
| **VeterinerHizmetleri** | Hangi veterinerin hangi hizmetleri verdiği (çoka-çok ara tablo). |
| **VeterinerUzmanliklari** | Veteriner ile uzmanlık alanları arasındaki çoka-çok ara tablo. |
| **MusaitlikSaatleri** | Veterinerin haftanın hangi günü, saat kaçtan kaça çalıştığı. Bir güne birden fazla aralık girilebilir. |
| **EvcilHayvanlar** | Üyenin hayvanları: tür, ırk, doğum tarihi, kilo, fotoğraf. |
| **AsiKayitlari** | Hayvanın yapılan aşıları ve bir sonraki doz tarihi (aşı takvimi bu tablodan çıkar). |
| **Randevular** | Hayvan, veteriner, hizmet, başlangıç/bitiş zamanı, o anki ücret ve durum (`Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi`, `IptalEdildi`). |
| **MuayeneNotlari** | Randevu sonunda veterinerin yazdığı teşhis, tedavi ve notlar. Randevu ile 1-1. |

### İlişkiler

- Bir **klinik** birden çok hizmet ve veteriner içerir (1-N).
- **Veteriner – Hizmet** ve **Veteriner – Uzmanlık Alanı** çoka-çok ilişkidir (EF Core ara tabloyu otomatik oluşturur).
- Bir **üye** birden çok evcil hayvana sahiptir (1-N); bir **evcil hayvanın** birden çok aşı kaydı ve randevusu olur (1-N).
- Her **randevu** bir hayvan, bir veteriner ve bir hizmete bağlıdır; en fazla bir **muayene notu** olur (1-1).
- Veteriner kaydı ile giriş hesabı (`Kullanici`) arasında 1-1 ilişki vardır; veteriner panele bu hesapla girer.

---

## 5. Güvenlik ve Yetkilendirme

- **Rol tabanlı yetki:** Controller'lar `[Authorize(Roles = ...)]` ile korunur. Admin paneli sadece Admin'e, veteriner paneli sadece Veteriner'e, hayvan ve randevu sayfaları sadece Üye'ye açıktır.
- **Adres çubuğundan ID değiştirme (IDOR) koruması:** Kayıtlar her zaman giriş yapan kullanıcıya göre filtrelenmiş sorgudan çekilir (ör. `KullanicininHayvanlari()`, veterinerin kendi randevuları). Başkasına ait bir kaydın ID'si yazılırsa kayıt "hiç yokmuş gibi" **404** döner; böylece kaydın var olup olmadığı bile anlaşılamaz. Bu kural web arayüzünde, API'de ve MCP'de aynıdır.
- **CSRF koruması:** Tüm POST formları `[ValidateAntiForgeryToken]` ile korunur.
- **Open Redirect koruması:** Girişten sonra sadece site içi adreslere (`Url.IsLocalUrl`) dönülür.
- **Hesap kilitleme:** Art arda hatalı girişlerde hesap geçici olarak kilitlenir.
- **Dosya yükleme:** Sadece `.jpg`, `.jpeg`, `.png`, `.webp` ve en fazla 2 MB fotoğraf kabul edilir; dosya rastgele (GUID) bir adla, proje klasörünün dışında saklanır.
- **API:** Giriş yapılmamışsa giriş sayfasına yönlendirme yerine **401**, rol yetmiyorsa **403** döner.
- **MCP erişim anahtarı:** Anahtar kullanıcıya sadece bir kez gösterilir; veritabanında anahtarın kendisi değil, **SHA-256 özeti** saklanır. İptal edilen anahtar hemen geçersiz olur.
- **Depoda gizli bilgi yok:** Veritabanı SQLite olduğu için bağlantı dizesinde parola yoktur. Kişisel MCP anahtarı içeren `.mcp.json` dosyası `.gitignore` ile depo dışında tutulur; depoda sadece anahtarsız örnek (`mcp-ayar-ornegi.json`) vardır.

---

## 6. Ekran Görüntüleri

<!-- Ekran görüntüleri docs/ekran-goruntuleri klasörüne eklenecek. -->

| | |
|---|---|
| **Ana sayfa** | **Kayıt ve giriş** |
| ![Ana sayfa](docs/ekran-goruntuleri/01-ana-sayfa.png) | ![Kayıt](docs/ekran-goruntuleri/02-kayit.png) |
| **Evcil hayvanlarım** | **Aşı kayıtları ve aşı takvimi** |
| ![Evcil hayvanlar](docs/ekran-goruntuleri/03-evcil-hayvanlar.png) | ![Aşı kayıtları](docs/ekran-goruntuleri/04-asi-kayitlari.png) |
| **Randevu alma (boş saatler)** | **Randevularım** |
| ![Randevu al](docs/ekran-goruntuleri/05-randevu-al.png) | ![Randevularım](docs/ekran-goruntuleri/06-randevularim.png) |
| **Veteriner paneli** | **Muayene notu** |
| ![Veteriner paneli](docs/ekran-goruntuleri/07-veteriner-paneli.png) | ![Muayene notu](docs/ekran-goruntuleri/08-muayene-notu.png) |
| **Admin paneli** | **Veteriner çalışma saatleri (Admin)** |
| ![Admin paneli](docs/ekran-goruntuleri/09-admin-paneli.png) | ![Çalışma saatleri](docs/ekran-goruntuleri/10-calisma-saatleri.png) |
| **Başkasının kaydına erişim denemesi (404)** | **API dokümanı (Scalar)** |
| ![404](docs/ekran-goruntuleri/11-yetkisiz-erisim-404.png) | ![Scalar](docs/ekran-goruntuleri/12-scalar.png) |
| **Evcil hayvan detayı (fotoğraf yükleme)** | **Yetkisiz rol erişimi (Üye → Admin sayfası)** |
| ![Evcil hayvan detayı](docs/ekran-goruntuleri/15-evcil-hayvan-detay.png) | ![Erişim engellendi](docs/ekran-goruntuleri/16-erisim-engellendi.png) |

---

## 7. REST API

Tüm uçlar `/api` altındadır. Kimlik doğrulama web arayüzüyle aynı oturum çereziyle yapılır. Geliştirme ortamında etkileşimli API dokümanı **`/scalar`** adresinde, OpenAPI sözleşmesi **`/openapi/v1.json`** adresindedir. Projedeki `ApiTestleri.http` dosyası Visual Studio'dan istek göndermek için hazır örnekler içerir.

### Uç noktalar

| Metot | Adres | Yetki | Açıklama |
|---|---|---|---|
| GET | `/api/klinikler?ara=` | Herkes | Klinik listesi (ada veya adrese göre arama) |
| GET | `/api/klinikler/{id}` | Herkes | Kliniğin hizmetleri ve veterinerleriyle ayrıntısı |
| GET | `/api/evcil-hayvanlar` | Üye | Kendi hayvanları |
| GET | `/api/evcil-hayvanlar/{id}` | Üye | Kendi hayvanının ayrıntısı |
| POST | `/api/evcil-hayvanlar` | Üye | Hayvan ekleme → `201 Created` |
| PUT | `/api/evcil-hayvanlar/{id}` | Üye | Hayvan güncelleme → `204 No Content` |
| DELETE | `/api/evcil-hayvanlar/{id}` | Üye | Hayvan silme (randevusu varsa `409`) |
| GET | `/api/randevular?durum=` | Üye, Veteriner | Üye: kendi randevuları, veteriner: kendisine gelenler |
| GET | `/api/randevular/{id}` | Üye, Veteriner | Randevu ayrıntısı, muayene notu ve hayvanın geçmiş muayeneleri |
| GET | `/api/randevular/musait-saatler?veterinerId=&hizmetId=&tarih=` | Üye | Veterinerin o gün o hizmet için boş saatleri |
| POST | `/api/randevular` | Üye | Randevu oluşturma → `201 Created` |
| POST | `/api/randevular/{id}/iptal` | Üye | Randevu iptali |
| POST | `/api/randevular/{id}/onayla` | Veteriner | Randevu onayı |
| POST | `/api/randevular/{id}/reddet` | Veteriner | Randevu reddi |
| PUT | `/api/randevular/{id}/muayene-notu` | Veteriner | Muayene notu yazma/güncelleme (randevu Tamamlandı olur) |
| GET | `/api/raporlar/ozet?baslangic=&bitis=` | Admin | Genel özet: duruma göre randevu sayıları, ciro, üye/hayvan/veteriner sayısı |
| GET | `/api/raporlar/klinikler?baslangic=&bitis=` | Admin | Klinik bazında randevu sayısı, ciro, en çok tercih edilen hizmet |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | Admin | En çok tercih edilen hizmetler |
| GET | `/api/raporlar/veterinerler?baslangic=&bitis=` | Admin | Veteriner performansı: onay oranı, tamamlanan randevu, ciro |
| GET | `/api/raporlar/aylik?baslangic=&bitis=` | Admin | Aylara göre randevu ve ciro |

### HTTP durum kodları

| Kod | Anlamı |
|---|---|
| `200 OK` | Başarılı okuma veya işlem |
| `201 Created` | Kayıt oluşturuldu (`Location` başlığında yeni kaydın adresi) |
| `204 No Content` | Güncelleme/silme başarılı, gövde yok |
| `400 Bad Request` | Doğrulama hatası (`ValidationProblemDetails`, alan bazında Türkçe mesajlar) |
| `401 Unauthorized` | Giriş yapılmamış |
| `403 Forbidden` | Giriş var ama rol yetmiyor |
| `404 Not Found` | Kayıt yok **veya başka kullanıcıya ait** |
| `409 Conflict` | İş kuralı engeli (dolu saat, randevusu olan hayvanı silme, yanlış durum geçişi) |

### LINQ kullanımı

Rapor uçlarının hepsi isteğe bağlı `baslangic` ve `bitis` (yyyy-MM-dd) tarih filtresi alır.

Rapor uçları (`Services/RaporServisi.cs`) LINQ ile veritabanında gruplama ve sayım yapar. Örneğin veteriner performansında `GroupBy` ile her veterinerin randevuları gruplanır, `Count(r => r.Durum == ...)` ile duruma göre sayılır ve onay oranı hesaplanır. Klinik ve randevu uçları da `Select` ile sadece gereken alanları DTO'ya **projekte** eder; gereksiz veri veritabanından çekilmez.

### Örnek istek / cevap 1: Klinik listesi

**İstek**

```http
GET /api/klinikler
```

**Cevap: `200 OK`**

```json
[
  {
    "id": 2,
    "ad": "Can Dostlar Hayvan Hastanesi",
    "adres": "Ankara/Beypazarı",
    "telefon": "0312 456 56 90",
    "acilisSaati": "08:30:00",
    "kapanisSaati": "20:00:00",
    "hizmetSayisi": 3,
    "veterinerSayisi": 1
  },
  {
    "id": 3,
    "ad": "Pati Veteriner Kliniği",
    "adres": "İstanbul/Üsküdar",
    "telefon": "0216 456 78 89",
    "acilisSaati": "09:00:00",
    "kapanisSaati": "18:00:00",
    "hizmetSayisi": 4,
    "veterinerSayisi": 1
  },
  {
    "id": 4,
    "ad": "Sevgi Dolu Bakım Pet Kliniği",
    "adres": "Ankara/Yenimahalle",
    "telefon": "0312 213 56 81",
    "acilisSaati": "06:00:00",
    "kapanisSaati": "20:00:00",
    "hizmetSayisi": 4,
    "veterinerSayisi": 1
  }
]
```

### Örnek istek / cevap 2: Randevu oluşturma (üye girişiyle)

**İstek**

```http
POST /api/randevular
Content-Type: application/json

{
  "evcilHayvanId": 5,
  "veterinerId": 1,
  "hizmetId": 7,
  "baslangic": "2026-12-10T14:00:00",
  "aciklama": "Sol ön bacağını kullanmıyor."
}
```

**Cevap: `201 Created`** (`Location: /api/randevular/12`)

```json
{
  "randevu": {
    "id": 12,
    "hayvanAdi": "Pamuk",
    "hayvanTuru": "Kedi",
    "sahipAdi": "Ela Kaya",
    "veterinerAdi": "Dr. Ayşe Durmaz",
    "klinikAdi": "Sevgi Dolu Bakım Pet Kliniği",
    "hizmetAdi": "Röntgen",
    "baslangic": "2026-12-10T14:00:00",
    "bitis": "2026-12-10T14:30:00",
    "ucret": 1000.00,
    "durum": "Bekliyor",
    "durumMetni": "Onay bekliyor",
    "aciklama": "Sol ön bacağını kullanmıyor.",
    "muayeneNotuVar": false
  },
  "muayeneNotu": null,
  "gecmisMuayeneler": []
}
```

**Aynı saate ikinci istek: `409 Conflict`**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "Bu saat dolu. Lütfen başka bir saat seçin."
}
```

---

## 8. MCP Sunucusu

Uygulama, **Model Context Protocol (MCP)** destekleyen yapay zekâ asistanlarının (GitHub Copilot, Claude vb.) kullanabileceği bir MCP sunucusu içerir. Adres: **`/mcp`** (HTTP taşıma). Araçlar `Mcp/VeterinerMcpAraclari.cs` dosyasındadır ve randevu oluştururken web arayüzü ve API ile **aynı `IRandevuServisi`'ni** kullanır; çakışma, çalışma saati ve sahiplik kuralları burada da geçerlidir.

### Araçlar

| Araç | Tür | Parametreler | Açıklama |
|---|---|---|---|
| `klinikleri_listele` | Okuma | — | Tüm klinikleri; her kliniğin hizmetlerini (id, ad, süre, ücret) ve veterinerlerini (id, ad, verdiği hizmetler) döndürür. |
| `musait_saatleri_getir` | Okuma | `veterinerId`, `hizmetId`, `tarih` (yyyy-MM-dd) | Veterinerin o gün o hizmet için boş başlangıç saatlerini döndürür. |
| `randevu_olustur` | **Yazma** | `hayvanAdi`, `veterinerId`, `hizmetId`, `baslangic` (yyyy-MM-dd HH:mm), `aciklama` (isteğe bağlı) | Giriş yapan üyenin hayvanı için randevu oluşturur. Hayvan adı sadece o üyenin kendi hayvanları arasında aranır. |

### Yetkilendirme

`/mcp` adresine anahtarsız istek **401** alır. Her kullanıcı kendi anahtarını oluşturur:

1. Siteye giriş yapın ve menüden **MCP Anahtarım** sayfasını açın.
2. **Anahtar oluştur** düğmesine basın. Anahtar (`vk_...`) sadece bir kez gösterilir; kopyalayın.
3. Asistan, isteklerde `Authorization: Bearer <anahtar>` başlığını gönderir. Sunucu anahtarın SHA-256 özetini veritabanındakiyle karşılaştırır ve isteği o kullanıcı adına (rolleriyle birlikte) çalıştırır.
4. Anahtar aynı sayfadan yenilenebilir veya iptal edilebilir.

![MCP Anahtarım sayfası](docs/ekran-goruntuleri/17-mcp-anahtarim.png)

### Visual Studio (GitHub Copilot) ile bağlanma

Çözüm klasörüne `.mcp.json` adında bir dosya oluşturun (`mcp-ayar-ornegi.json` dosyasını kopyalayıp anahtarı yazabilirsiniz). Bu dosya `.gitignore`'dadır, depoya gönderilmez.

```json
{
  "servers": {
    "veteriner-klinigi": {
      "type": "http",
      "url": "https://localhost:7249/mcp",
      "headers": {
        "Authorization": "Bearer BURAYA_MCP_ANAHTARINIZ"
      }
    }
  }
}
```

Uygulama çalışırken Copilot Sohbeti'ni **Agent** modunda açın; araçlar listesinde `veteriner-klinigi` sunucusu ve üç araç görünür. Örnek istek:

> Kliniklerini listele. Sevgi Dolu Bakım Pet Kliniği'nde Dr. Ayşe Durmaz'ın 10 Aralık için röntgen saatlerine bak ve Pamuk için ilk boş saate randevu oluştur.

Asistan sırasıyla `klinikleri_listele`, `musait_saatleri_getir` ve `randevu_olustur` araçlarını çağırır.

### MCP istemcisinden çağrı ekran görüntüleri

<!-- Ekran görüntüleri docs/ekran-goruntuleri klasörüne eklenecek. -->

![Copilot araç listesi](docs/ekran-goruntuleri/13-mcp-araclar.png)

![Copilot ile randevu oluşturma](docs/ekran-goruntuleri/14-mcp-randevu-olustur.png)

---

## 9. Kurulum ve Çalıştırma

### Gereksinimler

- .NET 10 SDK
- Visual Studio 2026 (veya `dotnet` komut satırı)

### Adımlar

```bash
git clone https://github.com/SudeNurTemucin/VeterinerKlinigiRandevuSistemi.git
cd VeterinerKlinigiRandevuSistemi
dotnet run --project VeterinerKlinigiRandevuSistemi
```

- Uygulama ilk açılışta **migration'ları kendisi uygular**; `veteriner.db` SQLite dosyası yoksa oluşturulur. Ayrı bir veritabanı kurulumu gerekmez.
- Roller (Admin, Veteriner, Uye) ve yönetici hesabı otomatik oluşturulur.
- Visual Studio'da **Ctrl+F5** (hata ayıklamadan başlat) ile çalıştırılması önerilir.

### Varsayılan yönetici hesabı

| E-posta | Şifre |
|---|---|
| b241210108@sakarya.edu.tr | sau |

### İlk kullanım

Yeni veritabanında sadece yönetici hesabı bulunur. Sistemi denemek için:

1. Yönetici hesabıyla girip **Admin Paneli**'nden klinik, hizmet ve uzmanlık alanı ekleyin.
2. Veteriner ekleyin (veteriner için giriş hesabı da oluşturulur), verdiği hizmetleri ve haftalık çalışma saatlerini girin.
3. Çıkış yapıp **Kayıt Ol** ile bir üye hesabı açın, evcil hayvan ekleyin ve randevu alın.
4. Veteriner hesabıyla girip randevuyu onaylayın; randevu günü geldiğinde muayene notu yazın.

### Kullanılan NuGet paketleri

- Microsoft.EntityFrameworkCore.Sqlite (10.0.x)
- Microsoft.EntityFrameworkCore.Tools (10.0.x)
- Microsoft.AspNetCore.Identity.EntityFrameworkCore (10.0.x)
- Microsoft.AspNetCore.OpenApi (10.0.x)
- Scalar.AspNetCore
- ModelContextProtocol.AspNetCore
