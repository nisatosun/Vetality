# PROJECT_STATUS — Vetality (Proje Hafızası)

> Her oturumun başında okunur, her oturumun sonunda güncellenir.
> Durum: ✅ Tamamlandı · 🔄 Devam ediyor · ⏳ Bekliyor
> Son teslim: **18 Aralık 2026** · Bugünden itibaren her gün en az 1 commit hedefi.

## Şu an neredeyiz?
- **Son tamamlanan oturum:** 01 – Kurulum ve GitHub (29.11.2026)
- **Sıradaki oturum:** 02 – Veritabanı ve EF Core (30.11.2026)
- **Sıradaki ilk iş:** Vetality için PostgreSQL konteynerini **5433** portunda ve adlandırılmış volume ile oluşturmak (5432 başka projede dolu), ardından User Secrets'a bağlantı dizesi.

## Oturum planı
| Oturum | Kapsam | Gereksinimler | Hedef tarih | Durum |
|---|---|---|---|---|
| 00 | Proje analizi ve mimari: dokümanların okunması, doğrulama | — | 29 Kas | ✅ |
| 01 | Kurulum ve GitHub: ortam kontrolü, repo, .gitignore, README ile ilk commit (Bölüm A); çözüm + MVC iskeleti, Bootstrap layout (Bölüm B) | G1, R1, S10, G3 | 29 Kas | ✅ |
| 02 | Veritabanı ve EF Core: Npgsql, User Secrets, entity'ler, Fluent API, ilk migration, ER diyagramı | S10, R2 (ER) | 30 Kas | ⏳ |
| 03 | Identity ve roller: ApplicationUser, 3 rol, admin seed, kayıt/giriş, politikalar, rol bazlı menü, admin paneli iskeleti, demo kullanıcılar; **sonunda 20 dk erken MCP "whoami" denemesi (D33)** | S4, S5, S6, S7, F7 | 2 Ara | ⏳ |
| 04 | Hizmet ve veteriner işlemleri: klinik bilgisi + çalışma saatleri, hizmet CRUD, veteriner CRUD, uzmanlık, hizmet atama, müsaitlik | F1–F6, S2, S3 | 3–4 Ara | ⏳ |
| 05 | Hayvan ve aşı işlemleri: sahiplik kontrollü hayvan CRUD, fotoğraf, aşı CRUD | F7–F9, S2, S3, S8 | 5–6 Ara | ⏳ |
| 06 | Randevu sistemi: uygun saat, çakışma, snapshot, onay/red/iptal/tamamla, muayene notu, jQuery formu | F6, F10–F14, S2, S3, S8 | 7–9 Ara | ⏳ |
| 07 | REST API ve LINQ: DTO, filtreler, rapor ucu, HTTP kodları, `.http` testleri | F15–F17, S9 | 10 Ara | ⏳ |
| 08 | MCP: token yetkisi, 3+ araç, MCP Inspector testi | F18–F20 | 11–12 Ara | ⏳ |
| 09 | Frontend ve tasarım: rol bazlı dashboard'lar, responsive, hata mesajları | S1, S4 | 13–14 Ara | ⏳ |
| 10 | Test ve güvenlik: IDOR testleri, kenar durumlar, düzeltmeler | S3, S8, G3 | 15 Ara | ⏳ |
| 11 | README ve teslim: ER, ekran görüntüleri, API örnekleri, MCP görüntüleri, SABİS .txt | R1, R2, T1 | 16 Ara | ⏳ |
| 12 | Sunum hazırlığı: kod turu, DECISIONS üzerinden "neden?" provası, demo senaryosu | T3 | 17 Ara | ⏳ |
| — | Tampon (gecikmeler için) | | 18 Ara | |

## Gereksinim kontrol listesi
| Kod | Gereksinim | Oturum | Durum |
|---|---|---|---|
| G1 | Herkese açık repo, ilk commit'te README | 01 | ✅ |
| R1 | README başı: başlık, no, ad soyad, grup, GitHub linki | 01 / 11 | 🔄 (başlık bilgileri hazır; 11'de son kontrol) |
| S10 | Teknoloji yığını | 01–08 | 🔄 (.NET 10 MVC, C#, Bootstrap 5, jQuery hazır) |
| G3 | Parola / anahtar repoda yok | 01 (sürekli) | 🔄 (şu ana kadar temiz; her commit'te kontrol) |
| S10a | Code First + Migration (S10'un alt maddesi) | 02 | ⏳ |
| S5 | Kayıt sayfası | 03 | ⏳ |
| S6 | 3 rol + rol bazlı yetkilendirme | 03 | ⏳ |
| S7 | Admin: b241200044@sakarya.edu.tr / sau | 03 | ⏳ |
| S4 | Admin paneli | 03, 04, 09 | ⏳ |
| F1 | Klinik bilgisi + çalışma saatleri | 04 | ⏳ |
| F2 | Hizmet + süre + ücret | 04 | ⏳ |
| F3 | Veteriner tanımlama | 04 | ⏳ |
| F4 | Uzmanlık alanları | 04 | ⏳ |
| F5 | Verebildiği hizmetler | 04 | ⏳ |
| F6 | Müsaitlik; randevu yalnızca bu aralıkta | 04, 06 | ⏳ |
| F7 | Üyelik + birden fazla hayvan | 03, 05 | ⏳ |
| F8 | Tür, ırk, doğum tarihi, kilo, fotoğraf | 05 | ⏳ |
| F9 | Aşı kaydı (ad, tarih, sonraki doz) | 05 | ⏳ |
| F11 | Randevu: hayvan + hizmet + hekim seçimi | 06 | ⏳ |
| F12 | Müsaitlik + çakışma, süre dahil, uyarı | 06 | ⏳ |
| F13 | Randevu detayları saklanır | 06 | ⏳ |
| F14 | Bekliyor → Admin/Vet onay-red | 06 | ⏳ |
| F10 | Muayene notu | 06 | ⏳ |
| S2 | CRUD: Hizmet, Veteriner, Hayvan, Aşı, Randevu | 04–06 | ⏳ |
| S3 | İstemci + sunucu validation | 04–06 | ⏳ |
| S8 | ID değiştirerek erişim engeli | 05–08, 10 | ⏳ |
| F15 | REST API ile DB iletişimi | 07 | ⏳ |
| F16 / S9 | API'de LINQ filtreleme | 07 | ⏳ |
| F17 | DTO + doğru HTTP kodları | 07 | ⏳ |
| F18 | MCP: 3+ araç, 1+ yazma | 08 | ⏳ |
| F19 | MCP ortak servis katmanını kullanır | 08 | ⏳ |
| F20 | MCP yetkili, yalnızca kendi verisi | 08 | ⏳ |
| S1 | Front-end, responsive | 01–09 | 🔄 (Bootstrap layout, mobil test edildi) |
| R2 | README: tanıtım, ER, ekran görüntüleri, API, MCP | 02, 07, 08, 11 | ⏳ |
| G2 | 10 farklı günde 10 commit | Sürekli | 🔄 (2/10 gün: 29 Kas, 30 Kas) |
| T1 | SABİS .txt | 11 | ⏳ |
| T2 | Teslimden sonra repo dondurulur | Teslim | ⏳ |
| T3 | Yüz yüze sunum; açıklanamayan kod puan almaz | 12 (sürekli) | ⏳ |

## Oturum günlüğü
<!-- Her oturum sonunda yeni bir blok ekle -->
### Oturum 00 – Proje Analizi ve Mimari (29.11.2026)
- Yapılanlar: CLAUDE.md ve docs/ dosyaları okundu; özet, çelişki/eksik listesi, gereksinim karşılama kontrolü ve teknik risk raporu hazırlandı. Kod yazılmadı.
- Sonuç: Rapordaki sorular karara bağlandı → DECISIONS.md D15–D34 (Oturum 01 başında işlendi). ARCHITECTURE.md bu kararlara göre güncellendi; CLAUDE.md'deki migration komutuna `--output-dir Data/Migrations` eklendi.
- Eklenen / değişen dosyalar: (Oturum 01 başında) docs/DECISIONS.md, docs/ARCHITECTURE.md, docs/PROJECT_STATUS.md, CLAUDE.md
- Test sonuçları: — (kod yok)
- Bilinen sorunlar / açık sorular: kültür/ondalık (04), API CSRF + 401 (07), eş zamanlı randevu (06).
- Sıradaki ilk iş: Oturum 01 – ortam kontrolü.

### Oturum 01 – Kurulum ve GitHub (29.11.2026)
- Yapılanlar:
  - Oturum 00 kararları dokümanlara işlendi (D15–D34, açık kararlar, ARCHITECTURE güncellemesi, CLAUDE.md migration komutu).
  - Ortam: .NET SDK 10.0.403 ✅ · `dotnet-ef` 10.0.15 global araç olarak kuruldu · `gh` 2.106.0 kuruldu, `nisatosun` olarak giriş (HTTPS) · Git 2.50.1 · Docker Desktop çalışıyor.
  - Docker: Vetality'ye ait PostgreSQL konteyneri henüz yok; 5432 portu başka bir projenin konteynerinde (`itsm-postgres`) dolu.
  - `.gitignore` (`dotnet new gitignore` + Vetality bölümü: `.DS_Store`, `docs/*.pdf`, `wwwroot/uploads/`, `.env`). `git init -b main`.
  - İlk commit (README ile) atıldı; GitHub'da **herkese açık** `nisatosun/Vetality` reposu oluşturuldu ve push edildi.
  - `Vetality.slnx` + kimlik doğrulamasız `Vetality.Web` MVC projesi (net10.0, D30), çözüme eklendi.
  - Layout Türkçeleştirildi (`lang="tr"`, Vetality markası, Ana Sayfa linki, Giriş/Kayıt için Razor yorumu, `© 2026 Vetality`); Privacy sayfası/aksiyonu kaldırıldı; ana sayfaya karşılama metni.
- Eklenen / değişen dosyalar: `.gitignore`, `Vetality.slnx`, `Vetality.Web/` (şablon), `Views/Shared/_Layout.cshtml`, `Views/Home/Index.cshtml`, `Controllers/HomeController.cs` (değişti), `Views/Home/Privacy.cshtml` (silindi), `docs/DECISIONS.md`, `docs/ARCHITECTURE.md`, `docs/PROJECT_STATUS.md`, `CLAUDE.md`.
- Test sonuçları:
  - `git check-ignore`: `.DS_Store` (satır 486) ve `docs/2026-WebProgramlamaProjeOdevi.pdf` (satır 488) yok sayılıyor; `bin/` ve `obj/` (satır 33–34) yok sayılıyor.
  - Şablon kütüphaneleri: Bootstrap 5.3.3, jQuery 3.7.1, jquery-validation 1.21.0, jquery-validation-unobtrusive 4.0.0.
  - `dotnet build`: 0 uyarı, 0 hata.
  - `dotnet run`: http://localhost:5005 → `/` 200 (lang, başlık, karşılama, footer doğru), `/Home/Privacy` 404.
  - Tarayıcı (geliştirici): masaüstü ve mobil (iPhone 16) görünüm doğru, hamburger menü çalışıyor, console'da hata yok.
  - appsettings / launchSettings: gizli bilgi yok.
- Alınan teknik kararlar (bu oturumda uygulananlar):
  - D15–D34 dokümanlara işlendi (gerekçeler DECISIONS.md'de).
  - MVC projesi `--auth` olmadan oluşturuldu (D30): hazır Identity UI ve SQLite gelmedi; Identity Oturum 03'te kendi controller'larımızla eklenecek.
  - `.gitignore` yorumları ayrı satırlara yazıldı: satır sonundaki `#` desenin parçası sayılır ve kuralı bozar; doğrulama `grep` yerine `git check-ignore -v` ile yapıldı.
  - `wwwroot/lib` (Bootstrap, jQuery, validation) repoya dahil edildi: paket yöneticisi kullanılmıyor; klonlayan kişi (hoca) stilsiz/validation'sız sayfa görmesin.
  - Varsayılan çalışma profili `http` (localhost:5005) bırakıldı; HTTPS kararı MCP ihtiyacıyla Oturum 08'de.
  - Vetality PostgreSQL konteyneri `5433` portunda olacak (5432 başka projede dolu).
  - CRLF → LF uyarıları zararsız: şablon dosyaları Windows satır sonlarıyla geliyor, Git repoda LF olarak saklıyor.
  - Commit'leri geliştirici kendisi atıyor; Claude Code yalnızca mesaj öneriyor.
- Bilinen sorunlar / açık sorular: HTTPS yönlendirme uyarısı (→ 08); ErrorViewModel taşınması (→ 02); PostgreSQL için 5432 dolu (→ 02, 5433 kullanılacak).
- Sıradaki ilk iş: Oturum 02 – PostgreSQL konteyneri (5433 + volume), User Secrets, Npgsql paketleri (eklemeden önce onay).

<!--
### Oturum NN – Başlık (GG.AA.YYYY)
- Yapılanlar:
- Eklenen / değişen dosyalar:
- Test sonuçları:
- Bilinen sorunlar / açık sorular:
- Sıradaki ilk iş:
-->

## Bilinen sorunlar / açık sorular
- ✅ **(Oturum 02 Adım 0'da işlendi → D35, ARCHITECTURE notu)** **Oturum 02 başında repoya işlenecek (30.11.2026 kararı):** `CLAUDE.md` yerelde tutulur, repoya girmez → `.gitignore`'a eklendi, `git rm --cached` ile takipten çıkarıldı ve `.claude/` klasörü de `.gitignore`a eklendi (commit `d238b5b`, önceki commit amend + `--force-with-lease`). DECISIONS.md'ye **D35** olarak yazılacak; ARCHITECTURE.md klasör yapısında CLAUDE.md'ye "(git dışı)" notu eklenecek; commit günlüğüne 3. satır eklenecek; G2 → 2/10 gün.
- ~~Npgsql DateTime/UTC saklama biçimi~~ → D29 ile kapandı.
- Ondalık sayı / kültür (ücret, kilo) → Oturum 04 (DECISIONS.md › Açık kararlar).
- API CSRF koruması ve 401 davranışı → Oturum 07.
- Eş zamanlı randevu isteği (aynı slot) → Oturum 06.
- `http` profiliyle çalışırken `HttpsRedirectionMiddleware: Failed to determine the https port for redirect` uyarısı (zararsız; HTTPS portu yok). MCP istemcilerinin HTTP/HTTPS ihtiyacıyla birlikte → **Oturum 08**'de değerlendirilecek.
- PostgreSQL 5432 portu başka projenin konteynerinde (`itsm-postgres`) dolu → Vetality konteyneri **Oturum 02**'de `5433:5432` ve adlandırılmış volume (`vetality-pgdata`) ile oluşturulacak.
- Şablondan gelen `Models/ErrorViewModel.cs` → Oturum 02'de `ViewModels/` klasörüne taşınacak (namespace ve `_ViewImports` güncellenecek).

## Commit günlüğü
| # | Tarih | Commit mesajı | Oturum |
|---|---|---|---|
| 1 | 29.11.2026 | `3db83dc` İlk commit: README, proje dokümanları ve .gitignore | 01 |
| 2 | 29.11.2026 | `1eefdb5` .NET 10 MVC çözüm iskeleti ve Türkçe Bootstrap layout eklendi | 01 |
| 3 | 30.11.2026 | `d238b5b` PROJECT_STATUS güncellendi, CLAUDE.md repodan çıkarıldı (+ `.claude/` gitignore) | 01 (ek) |
