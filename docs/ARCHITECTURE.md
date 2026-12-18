# Mimari — Vetality

> Karar numaraları (D1, D15 …) için bkz. `DECISIONS.md`.

## 1. Genel yapı
Tek ASP.NET Core MVC projesi. Katmanlar klasörlerle ayrılır. MVC, REST API ve MCP **aynı servisleri** çağırır.

```
  MVC Controller ─┐
  API Controller ─┼──► Services (iş kuralları + sahiplik kontrolü) ──► AppDbContext (EF Core) ──► PostgreSQL
  MCP Tool ───────┘
```

## 2. Depo ve klasör yapısı
```
Vetality/
├─ CLAUDE.md                (git dışı, yalnızca yerelde — D35)
├─ README.md
├─ .gitignore
├─ Vetality.slnx            (.NET 10'da varsayılan çözüm dosyası biçimi)
├─ docs/
│  ├─ REQUIREMENTS.md
│  ├─ ARCHITECTURE.md
│  ├─ DECISIONS.md
│  ├─ PROJECT_STATUS.md
│  ├─ ER.md                (ayrıntılı Mermaid ER diyagramı)
│  └─ images/              (ekran görüntüleri ve MCP görüntüleri — README'de kullanılır; ER diyagramı README'de Mermaid, D137)
└─ Vetality.Web/
   ├─ Models/Entities/      veritabanı varlıkları
   ├─ Models/Enums/         AppointmentStatus, Species
   ├─ Data/                 AppDbContext, Configurations/ (Fluent API), Seed/, Migrations/ (D18)
   ├─ Services/             IXxxService + XxxService (iş kuralları), ServiceResult,
   │                        PhotoStorage (hayvan ve hekim fotoğrafı: tür/boyut/ad kuralı tek yerde, D64, D119)
   │                        (istisna: Service entity'si için IServiceCatalogService / ServiceCatalogService — D41)
   ├─ DTOs/                 API (ve MCP) giriş/çıkış modelleri, FromEntity ile (D89)
   ├─ ViewModels/           MVC form ve ekran modelleri
   ├─ Controllers/          üye tarafı MVC controller'ları (McpTokensController dahil, D103) + AccountController (D30)
   ├─ Controllers/Api/      REST API: ApiControllerBase + *ApiController'lar (D89)
   ├─ Areas/Admin/          Admin paneli (Users: salt okunur kullanıcı listesi, D122)
   ├─ Areas/Vet/            Veteriner paneli (Availability: kendi çalışma saatleri, D121)
   ├─ Mcp/                  VetalityTools (araçlar), McpToolResults (sonuç → MCP cevabı, D101), token doğrulama (D53)
   ├─ Authorization/        Roles sabit sınıfı (D17), TurkishIdentityErrorDescriber, yardımcılar
   ├─ Views/                üye ve ortak sayfalar; Views/Home/Status (durum kodu sayfası, D115)
   ├─ Views/Shared/         _Layout, _RoleMenu (role göre menü, D114), _LoginPartial, _Notifications (TempData, D115),
   │                        _AppointmentFilter (D111), _StatusBadge, _StatusCard, _AppointmentDetails (D84), _Vaccinations,
   │                        _RejectForm, _RejectModal (listelerdeki red penceresi), _AppointmentInfo, _NoteFields, _PetPhoto;
   │                        Vet ve Admin'in ortak formları: ExaminationNote, VaccinationForm
   ├─ App_Data/uploads/     hayvan ve hekim fotoğrafları (git dışı, D64, D119)
   └─ wwwroot/              css/site.css (ortak tema), css/pages/ (sayfaya özel stil, D118), images/,
                            js/site.js (menü, onay sorusu, filtre, fotoğraf önizleme, red penceresi),
                            js/appointment-form.js (saat düğmeleri, özet; D72, D118),
                            js/{home,mcp-tokens,users,vet-availability}.js,
                            lib/ (Bootstrap, jQuery, bootstrap-icons, fonts — hepsi yerel)
```

Migration komutu: `dotnet ef migrations add <Ad> --project Vetality.Web --output-dir Data/Migrations` (D18).

**Giriş sayfaları (D108, D109):** herkese açık `/` (hizmetler, çalışma saatleri, iletişim veritabanından, D112). Girişten sonra Admin → `/Admin` (özet), Veteriner → `/Vet` (Günlük Programım), Üye → `/Pets`; site içi `returnUrl` varsa önce o. Yönlendirme yalnızca `AccountController`'da.

**Durum kodu sayfası (D115):** gövdesiz 400/404/405 cevapları `UseStatusCodePagesWithReExecute("/Home/Status/{0}")` ile Türkçe sayfa olur, durum kodu değişmez. `/api` ve `/mcp` yolları `UseWhen` ile hariçtir: onlar çıplak kod veya ProblemDetails döndürür (§7, §8).

## 3. Roller ve yetkiler
Rol adları (D17): `Admin`, `Veteriner`, `Uye` — kodda yalnızca `Roles` sabitleri üzerinden kullanılır.

| Yetki | Admin | Veteriner | Üye |
|---|:-:|:-:|:-:|
| Klinik bilgisi / çalışma saatleri | ✅ | – | – |
| Hizmet CRUD (referanslıysa soft delete, D20) | ✅ | – | – |
| Uzmanlık CRUD (seed + basit CRUD, D22) | ✅ | – | – |
| Veteriner CRUD (hesap, uzmanlık, hizmet, müsaitlik; D21) | ✅ | – | – |
| Evcil hayvan CRUD | Tümünü listeler ve detay görür, düzenlemez (D66) | Kendisiyle Bekliyor/Onaylandı/Tamamlandı randevusu olanların sayfasını görür: bilgiler, fotoğraf, aşılar, yalnızca kendisiyle olan randevular ve notları; sahibin yalnızca adı (D121), başka hekimin notları yok. Liste yok, giriş randevu detayından (D27, D77) | Yalnızca kendi hayvanları |
| Aşı kaydı CRUD | ✅ | Görebildiği hayvana ekler (hekim = kendisi); yalnızca kendi kayıtlarını düzenler/siler, Admin'in onun adına girdikleri dahil (D27, D65, D76) | Görüntüler |
| Çalışma saatleri (müsaitlik) | ✅ (tümü) | ✅ (yalnızca kendi, D121) | – |
| Kullanıcı listesi (salt okunur, D122) | ✅ | – | – |
| Randevu oluşturma | – (D15) | – | ✅ (kendi hayvanına) |
| Randevu düzenleme (hizmet/hekim/tarih) | – | – | ✅ (kendi, yalnızca Bekliyor; D19) |
| Randevu kalıcı silme | ✅ (D19) | – | – |
| Randevu onay / red (red nedeni zorunlu) | ✅ (tümü) | ✅ (yalnızca kendi) | – |
| Bekliyor randevuyu iptal | ✅ | – | ✅ (kendi) |
| Onaylanmış randevuyu iptal | ✅ | ✅ (kendi) | ✅ (kendi, randevu ileri tarihliyse) |
| Randevuyu "Tamamlandı" yapma (randevu saati geldikten sonra) | ✅ | ✅ (kendi) | – |
| Muayene notu (ekle + düzenle, silme yok; D75) | ✅ (tüm Tamamlandı) | ✅ (kendi Tamamlandı randevuları) | Görüntüler (randevu detayında) |
| Tüm randevuları görme | ✅ (sahip adı + e-posta) | Yalnızca kendi; sahibin yalnızca adı (D84); pasif hekim hiçbirini (D80) | Yalnızca kendi hayvanlarının |
| Raporlar (ciro) | ✅ | – | – |
| MCP | – | – | ✅ (yalnızca kendi verisi) |

## 4. Veri modeli (Oturum 02'de kesinleşti — InitialCreate)
- **ApplicationUser** : IdentityUser + FirstName, LastName, CreatedAt
- **ClinicInfo**: Id, Name, Address, Phone, Email, Description (tek satır)
- **ClinicWorkingHour**: Id, DayOfWeek, OpenTime, CloseTime, IsClosed
- **Service**: Id, Name, Description, DurationMinutes, Price (decimal), IsActive
- **Specialty**: Id, Name
- **Veterinarian**: Id, UserId (FK → AspNetUsers, unique), Title, Bio, IsActive, PhotoPath? (D119) (ad, soyad, e-posta ve telefon `ApplicationUser`'da: FirstName, LastName, Email, PhoneNumber — tekrar tutulmaz)
- **VeterinarianSpecialty**: VeterinarianId + SpecialtyId (M:N)
- **VeterinarianServiceOffering**: VeterinarianId + ServiceId (M:N — hekimin verebildiği hizmetler; ad D41)
- **VeterinarianAvailability**: Id, VeterinarianId, DayOfWeek, StartTime, EndTime (haftalık tekrar eden)
- **Pet**: Id, OwnerId (FK → AspNetUsers), Name, Species (enum), Breed, BirthDate, WeightKg, PhotoPath? (yalnızca dosya adı `<guid>.jpg/.png`; dosya `App_Data/uploads`'ta, D64)
- **Vaccination**: Id, PetId, VaccineName, AdministeredDate, NextDoseDate?, VeterinarianId?, Notes
- **Appointment**: Id, PetId, VeterinarianId, ServiceId, StartTime, EndTime, DurationMinutes*, Price*, Status, OwnerNote, RejectionReason, CreatedAt, DecidedAt
  (*snapshot: hizmet ücreti/süresi sonradan değişse de randevu ve ciro raporu bozulmaz)
- **ExaminationNote**: Id, AppointmentId (FK, unique → 1:1), Diagnosis, Treatment, Notes, CreatedAt
- **McpAccessToken**: Id, UserId, TokenHash, Name, CreatedAt, ExpiresAt?, RevokedAt?, LastUsedAt? (D120) (Oturum 03'te `AddMcpAccessToken` migration'ı ile eklendi — D37; `TokenHash` unique, `UserId` Cascade — D52)

Enum'lar (veritabanına **string** olarak yazılır, `HasConversion<string>()` — D32):
- `AppointmentStatus`: Pending (Bekliyor), Approved (Onaylandı), Rejected (Reddedildi), Completed (Tamamlandı), Cancelled (İptal)
- `Species`: Cat, Dog, Bird, Rodent, Reptile, Other

Tarih/saat türleri (D29):
| Alan | C# türü | PostgreSQL türü | Anlamı |
|---|---|---|---|
| Appointment.StartTime / EndTime | `DateTime` (Kind=Unspecified) | `timestamp without time zone` | Klinik yerel saati (Europe/Istanbul) |
| CreatedAt, DecidedAt, token tarihleri | `DateTime` (Kind=Utc) | `timestamptz` | Denetim alanları, UTC |
| Pet.BirthDate, Vaccination tarihleri | `DateOnly` | `date` | Saatsiz tarih |
| Müsaitlik / çalışma saatleri | `TimeOnly` | `time` | Haftalık tekrar eden saat |

"Şimdi" sunucunun saat diliminden bağımsız olarak **Europe/Istanbul** üzerinden hesaplanır (tek bir yardımcı: `Services/ClinicClock` — `Today` (05, D67); `Now`: Kind=Unspecified, `StartTime` ile karşılaştırılır (06, D42); `ToClinicTime(utc)`: UTC denetim zamanını ekranda klinik saatine çevirir; `ToUtc(klinikSaati)`: geçmiş tarihli kayıtların denetim zamanı için, demo seed (D79)).

Silme davranışları (D20):
| Varlık | Davranış |
|---|---|
| Service, Veterinarian | Referanslıysa soft delete (`IsActive=false`), değilse kalıcı silinir; hekim Identity kullanıcısıyla birlikte silinir (D56). Hekimde aşılar da referans sayılır (D40). FK'ler `Restrict` |
| Specialty | Hard delete; ara tablo (VeterinarianSpecialty) cascade |
| Pet | Randevusu varsa silme engellenir, neden gösterilir; yoksa Vaccination cascade + fotoğraf dosyası silinir |
| Appointment | Yalnızca Admin kalıcı siler (D19); ExaminationNote cascade |
| VeterinarianSpecialty, VeterinarianServiceOffering | Ara tablo (etiket): iki FK de cascade (D20 netleştirme) |
| VeterinarianAvailability | Hekime ait alt kayıt: cascade |
| Pet.OwnerId, Veterinarian.UserId | Kullanıcı silinmesi Restrict (D44) |

## 5. Servis iş kuralları (Services — tek yer)

İsimlendirme (D41): `Service` = hizmet **entity'si** (PDF'teki "hizmet"); hizmet iş kuralları `ServiceCatalogService`; hekim–hizmet M:N ara entity'si `VeterinarianServiceOffering`; `VeterinarianService` yalnızca hekim **iş kuralı sınıfıdır** (5.5).

### 5.1 Randevu oluşturma / düzenleme (AppointmentService)
Randevuyu yalnızca Üye oluşturur (D15). Oluşturulurken (ve düzenlenirken — D19) sırayla:
1. Hayvan çağıran kullanıcıya ait mi? (değilse "bulunamadı")
   Düzenlemede ayrıca: randevu bu kullanıcının mı ve durumu **Bekliyor** mu?
2. Hizmet aktif mi, hekim aktif mi, hekim bu hizmeti veriyor mu?
3. Başlangıç gelecekte mi? ("şimdi" = Europe/Istanbul, D29)
4. `EndTime = StartTime + Service.DurationMinutes`
5. [StartTime, EndTime] tamamen hekimin o günkü müsaitlik aralığında **ve** klinik çalışma saatlerinde mi?
6. Çakışma (`yeniBaşlangıç < mevcutBitiş && yeniBitiş > mevcutBaşlangıç`, yalnızca **Pending/Approved** randevular; uç uca bitişik randevu serbest; düzenlemede randevunun kendisi hariç):
   a. aynı **hekimin** randevularıyla,
   b. aynı **hayvanın** randevularıyla (D24).
7. Süre ve ücret snapshot olarak kaydedilir, durum = Pending.

Hata durumunda kullanıcıya **nedenini** söyleyen mesaj döner (MVC → form hatası, API → 400/409, MCP → açıklayıcı metin).

**Eş zamanlı istek (D71):** 6. kuraldaki çakışma kontrolü ve yazma tek **serializable transaction**'da çalışır; düzenlemede durumun hâlâ Bekliyor olduğu da transaction içinde yeniden kontrol edilir (D83). Aynı slota aynı anda gelen iki istekten yalnızca biri kaydedilir; PostgreSQL'in serileştirme hatası (40001) `Conflict` + "Bu saat için aynı anda başka bir işlem yapıldı, lütfen saati yeniden seçin." olur. Hayvan araya girip silinmişse sonuç hata kodundan değil veritabanındaki kayda bakılarak `NotFound` olur. "Yeni kayıt mı" bilgisi işlemin başında okunur (D71 Not 2).

### 5.2 Durum geçişleri (D23)
| Geçiş | Kim | Koşul |
|---|---|---|
| Bekliyor → Onaylandı | İlgili Vet, Admin | – |
| Bekliyor → Reddedildi | İlgili Vet, Admin | Red nedeni zorunlu |
| Bekliyor → İptal | Üye (kendi), Admin | – |
| Onaylandı → İptal | Üye (kendi), İlgili Vet, Admin | Üye için randevu ileri tarihli olmalı |
| Onaylandı → Tamamlandı | İlgili Vet, Admin | Randevu saati gelmiş olmalı |

Diğer tüm geçişler reddedilir. Muayene notu yalnızca Completed randevuya girilir.

- Kurallar `AppointmentService`'te tek tabloda (geçiş + kim + koşul); MVC butonları da aynı tablodan (`Can…ChangeTo`) çizilir. Geçiş `WHERE Status = eski` ile yazılır; araya başka bir değişiklik girdiyse "Randevunun durumu az önce değişti" (`Conflict`).
- `DecidedAt` yalnızca onay ve redde yazılır (D78).
- **D80b:** hizmet veya hekim pasifse **onay** `Conflict` döner; red ve iptal serbesttir. Pasif hekim Vet panelinde hiçbir randevuyu göremez (D80a).
- **D81:** başlama saati geçmiş bir Bekliyor randevu da onaylanabilir (ardından Tamamlandı yapılabilsin diye).

### 5.3 Uygun saat hesabı (D16)
Hekimin o günkü müsaitlik aralığı **sabit 15 dk** adımlarla taranır; her aday başlangıç için `[başlangıç, başlangıç + hizmet süresi]` aralığı 5.1'deki 5. ve 6a. kurallarla kontrol edilir. Geçmiş saatler ve dolu aralıklar elenir.

### 5.4 Hayvanı isimle bulma (D26, D102)
`PetService.FindOwnedByNameAsync(ownerId, name)` — tek metot. Yalnızca kullanıcının kendi hayvanları belleğe alınır; ad kırpılır ve **tam eşitlik**, **tr-TR** kültürüyle büyük/küçük harf duyarsız karşılaştırılır (`FINDIK` = `Fındık`, `findik` ≠ `Fındık`; kısmi ad eşleşmez).
- Tek eşleşme → hayvan.
- Birden fazla eşleşme → Validation, eşleşenler türü/ırkıyla listelenir. **Sınırlama:** aynı adlı iki hayvanda araç işlem yapmaz.
- Eşleşme yok → NotFound, kullanıcının kendi hayvanları listelenir (aranan ad başka üyenin hayvanı olsa da cevap aynıdır, S8).
- Hiç hayvan yok → NotFound, "Kayıtlı hayvanınız yok."
`asi_takvimi` ve `randevu_olustur` bu metodu kullanır.

### 5.5 Veteriner hesabı oluşturma (D21)
Admin hekim formunda ad, soyad, e-posta, ilk şifre (+ unvan, telefon (ApplicationUser.PhoneNumber'a yazılır, Veterinarian'da tutulmaz), uzmanlık, hizmetler) girer. `VeterinarianService` **tek transaction**'da: Identity kullanıcısı → `Veteriner` rolü → `Veterinarian` kaydı. Herhangi bir adım başarısızsa tümü geri alınır.

Uzmanlık ve hizmet atamaları da aynı transaction'da kaydedilir (düzenlemede tek `SaveChanges`). Aktif hizmetlerde formdaki seçim, pasif hizmetlerde mevcut atama geçerlidir; olmayan veya yeni gönderilen pasif hizmet Id'si kaydedilmez (D61).

### 5.6 Raporlar
Ciro raporu yalnızca **Completed** randevuları sayar; tutar olarak snapshot `Price` kullanılır (D25, D10).

### 5.7 Hekim müsaitliği (D58)
Yalnızca ekle/sil. Gün geçerli olmalı, başlangıç < bitiş; aynı hekimin aynı gündeki çakışan **veya bitişik** aralığı reddedilir. Klinik çalışma saatleri burada değil randevuda kontrol edilir (5.1).

### 5.8 Ondalık basamak (D63)
Ücret en fazla iki ondalık basamak alabilir; servis kontrol eder. Kilo (05) için de aynı kural geçerli.

### 5.9 Hayvan ve aşı (D64–D69)
- Sahiplik kontrolü `PetService`'te: üye metotları `ownerId` alır, başkasının hayvanı "bulunamadı" (404) olur; Admin için ayrı, yalnızca okuyan metotlar vardır (D66). Veteriner metotları `userId` alır ve tek bir D27 sorgusuyla (aktif hekim + bu hayvanla Bekliyor/Onaylandı/Tamamlandı randevu) erişimi kontrol eder; değilse 404.
- Fotoğraf: JPEG/PNG, en fazla 2 MB; tür dosyanın imzasından belirlenir, ad `Guid`; dosya `App_Data/uploads`'ta, yalnızca sahiplik kontrollü aksiyonla sunulur (D64).
- Hayvan silme: randevusu varsa engellenir; aşılar cascade, fotoğraf dosyası kayıttan sonra silinir (D69).
- Aşı: Admin girer; Veteriner D27 ile açık hayvana girer, kayıt her zaman kendi adına yazılır ve yalnızca kendi kayıtlarını düzenler/siler — başka hekimin kaydı 404 (D76). Hekim kontrolleri `PetService`'te, aşı kuralları değişmeden `VaccinationService`'te (D65, D67); servis aşının URL'deki hayvana ait olduğunu kontrol eder. `petId` ve `id` yalnızca adresten okunur (D85).
- Validation: tarihler gelecekte olamaz (`ClinicClock.Today`), kilo 0,01–999,99 ve iki ondalık; "sonraki doz > yapılış" yalnızca sunucuda (D67).

### 5.10 Gün sonu (D123)
"Gün dahil" üst sınırı tek yerde: `AppointmentService.EndOfDay(gün)` = ertesi günün gece yarısı, sorguda `StartTime < EndOfDay(gün)`. `9999-12-31`'in ertesi günü olmadığından `DateTime.MaxValue` döner (PostgreSQL'de `infinity`). Randevu listeleri, ciro raporu ve uygun saat hesabı kullanır.

## 6. Identity ve seed
- `--auth Individual` şablonu kullanılmaz; Identity, kendi `AccountController` + ViewModel'lerimizle eklenir (D30).
- Admin seed (D31): `b241200044@sakarya.edu.tr` / `sau`. Hash `PasswordHasher` ile elle üretilir, `CreateAsync` şifresiz çağrılır, `EmailConfirmed = true`. Üyelerin şifre politikası gevşetilmez (D11).
- Roller ve admin her ortamda seed edilir; uzmanlıklar da her ortamda, tablo boşsa seed edilir (D22, D55).
- **Demo verisi yalnızca Development** ortamında (D28) ve oturumlarla büyür: 03 kullanıcılar · 04 hizmet/uzmanlık/hekim/müsaitlik · 05 hayvan/aşı · 06 randevular. Hizmetler ve hekimler yalnızca hiç hizmet / hiç hekim yoksa eklenir (D62).

## 7. REST API (Oturum 07 — koddaki hâli, D86–D98)
- `DTOs/`: API'nin döndürdüğü ve aldığı modeller; entity asla dönmez (F17). Dönüşüm DTO'daki `FromEntity` / `FromResult` ile (D89); istek DTO'larında DataAnnotations + Türkçe mesaj (S3).
- `Controllers/Api/ApiControllerBase`: `[ApiController]`; `ServiceResult` → HTTP eşlemesinin **tek yeri** (`ProblemFor`), oturumdaki kullanıcı Id'si ve rol → servis metodu seçimi (`Viewer`). Controller'lar `*ApiController` adını ve açık route'u taşır (D89 notu).

| Metot | Uç | Yetki | Girdi | Dönen | Kodlar |
|---|---|---|---|---|---|
| GET | `/api/services` | Herkes | – | `ServiceDto[]` (yalnızca aktif) | 200 |
| GET | `/api/veterinarians?specialtyId=&serviceId=` | Giriş yapmış | query, ikisi isteğe bağlı | `VeterinarianDto[]` (yalnızca aktif; e-posta/telefon yok) | 200, 400, 401 |
| GET | `/api/availability?serviceId=&date=` | Giriş yapmış | query, ikisi zorunlu (`yyyy-MM-dd`) | `AvailableVeterinarianDto[]` (yalnızca boş saati olanlar) | 200, 400, 401 |
| GET | `/api/pets/{id}/vaccinations` | Sahibi / Vet (D27) / Admin (D66) | route | `VaccinationScheduleDto` (history + upcoming, D94) | 200, 401, 404 |
| GET | `/api/appointments?status=&from=&to=` | Üye kendi / Vet kendi (pasif → boş) / Admin tümü | query, isteğe bağlı | `AppointmentDto[]` | 200, 400, 401 |
| GET | `/api/appointments/{id}` | Rol bazlı (D92) | route | `AppointmentDto` | 200, 401, 404 |
| POST | `/api/appointments` | Üye (D15) | JSON gövde `CreateAppointmentRequest` | 201 + Location + `AppointmentDto` | 201, 400, 401, 403, 404, 409, 415 |
| PATCH | `/api/appointments/{id}/status` | Admin / Vet kendi / Üye kendi (geçiş tablosu, D23, D96) | route + JSON gövde `ChangeStatusRequest` | `AppointmentDto` | 200, 400, 401, 404, 409, 415 |
| GET | `/api/reports/service-summary?from=&to=` | Admin (yalnızca Completed, snapshot ücret; D25, D97) | query, isteğe bağlı | `ServiceSummaryDto` (satırlar + totalCount + totalRevenue) | 200, 400, 401, 403 |

`AppointmentDto`'da sahip bilgisi role göre (D84): Üye → yok, Vet → `ownerName`, Admin → `ownerName` + `ownerEmail`.

Bütün uçlarda ortak kurallar:
- Girişsiz istek → **401**, yanlış rol → **403**; yönlendirme yok (D87, .NET 10 davranışı). Başkasının kaydı ve olmayan Id → **404** (D14).
- Hata eşlemesi: Validation → 400, NotFound → 404, Conflict → 409 (D51, D89). Gövde ProblemDetails / ValidationProblemDetails, Türkçe (D91).
- Adres parametreleri `[FromRoute]`/`[FromQuery]`, gövde `[FromBody]` (D85).
- CSRF: SameSite=Lax cookie + yazma uçlarında `[Consumes("application/json")]` → form / `text/plain` 415 (D88).
- JSON: enum string (sayı da kabul edilir); saat ofsetsiz klinik saati, `Z`/ofset → 400 (D90).
- Test: `Vetality.Web/Vetality.Web.http` (elle) + curl (D98).

## 8. MCP (Oturum 08 — koddaki hâli, D99–D107)
- Paket: `ModelContextProtocol.AspNetCore` 2.4.0; uç nokta `/mcp` (Streamable HTTP). SDK **durumsuz** çalışır: oturum kimliği yok, her istek token'la ayrı doğrulanır.
- Yetkilendirme (D8, D53): istemci `Authorization: Bearer <token>` gönderir → `McpTokenAuthenticationHandler` → `McpTokenService.FindUserByTokenAsync` (SHA-256 hash, iptal/süre kontrolü). Yalnızca Üye rolü. Araçlar kullanıcıyı `IHttpContextAccessor` ile token'dan okur; kullanıcı Id'si hiçbir araçta parametre değildir (F20, S8).
- Token yok, geçersiz, iptal edilmiş veya yalnızca cookie → **401**; Admin/Veteriner token'ı → **403** (D107).

**Araçlar** (`Mcp/VetalityTools`; kural yok, yalnızca servis çağrısı — F19; araç adları Türkçe, C# adları İngilizce — D17):

| Araç | Parametreler | Servis metotları | Dönen | Hatalar |
|---|---|---|---|---|
| `hizmetleri_listele` | – | `AppointmentService.GetBookableServicesAsync` | `ServiceDto[]` (yalnızca aktif) | – |
| `uygun_saatler` | `hizmetId` (int), `tarih` (`yyyy-MM-dd`) | `AppointmentService.GetAvailableVeterinariansAsync` | `AvailableVeterinarianDto[]` (yalnızca boş saati olan hekimler; geçmiş tarih → boş) | tarih biçimi; olmayan/pasif hizmet |
| `asi_takvimi` | `hayvanAdi` | `PetService.FindOwnedByNameAsync` → `PetService.GetOwnedByIdAsync` → `VaccinationService.BuildSchedule` | `VaccinationScheduleDto` (history + upcoming) | 5.4'teki hatalar |
| `randevu_olustur` (**yazar**) | `hayvanAdi`, `hizmetId` (int), `veterinerId` (int), `baslangic` (`yyyy-MM-ddTHH:mm[:ss]`, ofsetsiz klinik saati) | `PetService.FindOwnedByNameAsync` → `AppointmentService.CreateAsync` → `AppointmentService.GetOwnedByIdAsync` | `AppointmentDto` (Bekliyor; Üye biçimi, sahip alanı yok — D84) | saat biçimi; `Z`/ofset (D90); 5.4; 5.1'deki tüm kurallar, çakışma nedeniyle birlikte |

- Sonuç (D101): `Mcp/McpToolResults` tek yer. Başarı → DTO'nun API ile aynı JSON'u; hata → `IsError = true` + servisin Türkçe mesajı.
- Bilinen sınırlama (D100): sayı olmayan `hizmetId`/`veterinerId` veya eksik parametrede SDK'nın genel İngilizce mesajı döner.
- **Token ekranı** `/McpTokens` (yalnızca Üye, D103, D104): oluştur (değer yalnızca o POST cevabında bir kez, `no-store`), listele (ad, oluşturma, durum; değer/hash yok), iptal (`RevokedAt`; başkasınınki 404).
- **HTTP (D105):** varsayılan `http` profili (`http://localhost:5005/mcp`); HTTPS yönlendirme uyarısı zararsız.
- **İstemciler (D34, D106):**
  - MCP Inspector: `npx @modelcontextprotocol/inspector`, Transport = Streamable HTTP, Custom Headers → `Authorization: Bearer <token>`. Görüntüler: `docs/images/mcp-inspector-*.png`.
  - VS Code: `.vscode/mcp.json` (git dışı); token dosyada yazmaz, `inputs` + `password: true` ile sorulur. VS Code görüntüsü alınmadı (D140); README'de yalnızca Inspector görüntüleri var.
