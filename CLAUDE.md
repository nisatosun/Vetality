# CLAUDE.md — Vetality

Bu dosya her oturumun başında otomatik okunur. Buradaki kurallar kalıcıdır.

## Proje
Vetality: ASP.NET Core MVC ile geliştirilen **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**.
Sakarya Üniversitesi, Web Programlama 2026-2027 Güz dönem ödevi. Bireysel proje.
Geliştirici: Elif Nisa Tosun (B241200044), A grubu. Son teslim: **18 Aralık 2026**.

## Her oturumun başında MUTLAKA oku
1. `docs/PROJECT_STATUS.md` → nerede kaldık, sıradaki iş ne (projenin hafızası)
2. `docs/REQUIREMENTS.md` → ödevin zorunlu gereksinimleri (F/S/G/R kodlarıyla)
3. `docs/ARCHITECTURE.md` → mimari, klasörler, veri modeli, API ve MCP planı
4. `docs/DECISIONS.md` → alınmış kararlar ve gerekçeleri

Bu dosyalarla çelişen bir şey yapman gerekirse önce dur ve sor.

## Teknoloji yığını (değiştirilemez)
- .NET 10 LTS, ASP.NET Core MVC, C#
- PostgreSQL (Docker'da çalışıyor) + EF Core + Npgsql, **Code First + Migration**
- ASP.NET Core Identity (roller: Admin, Veteriner, Uye)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery (+ jQuery Validation Unobtrusive)
- Geliştirme ortamı: macOS + VS Code + terminal (`dotnet` CLI)

Yeni bir NuGet paketi eklemeden önce nedenini açıkla ve onay al.

## Çalışma biçimi (ÇOK ÖNEMLİ)
Geliştirici öğrenci; amaç projeyi **anlayarak** geliştirmek ve sunumda savunabilmek.
- Yanıtların **Türkçe** olsun. Kod içindeki isimler (sınıf, metot, değişken) **İngilizce**; arayüz metinleri Türkçe.
- **Önce plan, sonra kod.** Her görevde önce ne yapacağını, hangi dosyaları oluşturup değiştireceğini listele ve **onay bekle**.
- Küçük adımlarla ilerle; tek seferde çok dosya yığma.
- Her yeni kavramı kısaca açıkla: ne, neden, projede nerede.
- Önemli satırları, sınıfları ve mimari tercihleri açıkla.
- Bir dosyayı değiştirmeden önce mevcut içeriğini oku. Var olmayan dosya/sınıf varsayma.
- Test etmediğin kodu çalışıyor gibi sunma. Her adımın sonunda **nasıl test edileceğini** söyle; mümkünse `dotnet build` ile doğrula.
- Hata çıkınca önce nedenini bul ve açıkla, sonra çözüm öner.
- Oturumun aşamasının dışına çıkma; sonraki aşamanın işine başlama.

## Mimari kurallar
- Tek proje: `Vetality.Web`. Katmanlar klasörlerle ayrılır (bkz. ARCHITECTURE.md).
- **İş kuralları yalnızca `Services/` içinde.** MVC controller, API controller ve MCP araçları aynı servis metotlarını çağırır. Kuralı asla iki yerde yazma.
- Repository pattern KULLANMA; servisler doğrudan `AppDbContext` kullanır.
- Controller'lar ince olur: girdi al → servisi çağır → sonucu View/HTTP koduna çevir.
- Entity'ler asla doğrudan API/MCP'den dönmez → **DTO**. Formlarda entity değil **ViewModel** kullan (overposting koruması).
- Servisler hata durumunda exception yerine sonuç nesnesi (başarı/hata mesajı) döndürür.

## Güvenlik kuralları (baştan uygulanır)
- **Sahiplik kontrolü servis katmanında:** üye yalnızca `OwnerId == currentUserId` olan hayvanları/randevuları görür; veteriner yalnızca kendi randevularını. Başkasının kaydı istenirse **404** (403 değil).
- Rol kontrolü: `[Authorize(Roles = ...)]` / politikalar.
- POST formlarında anti-forgery token.
- Validation hem istemci hem sunucu tarafında.
- **Gizli bilgi repoya girmez:** PostgreSQL bağlantı dizesi **User Secrets**'ta (`dotnet user-secrets`). `appsettings.json`'a parola yazma.
- Yüklenen fotoğraflarda tür/boyut kontrolü, rastgele dosya adı.

## Git
- Commit'leri geliştirici kendisi atar. Sen her mantıklı adımın sonunda **Türkçe, kısa bir commit mesajı öner**.
- Commit öncesi gizli dosya/parola sızmadığını kontrol et (`git status`).
- En az 10 farklı günde commit şartı var; geliştiriciyi hatırlat.

## Oturum kapanışı
Geliştirici "oturumu kapat" dediğinde `docs/PROJECT_STATUS.md`'yi şu şekilde güncelle:
- Bu oturumda yapılanlar, değişen/eklenen dosyalar, test sonuçları
- Gereksinim tablosunda durum değişiklikleri (✅ / 🔄 / ⏳)
- Bilinen sorunlar ve açık sorular
- Bir sonraki oturumun ilk işi
- Commit günlüğüne bugünün commit'leri
Gerekirse `docs/DECISIONS.md`'ye yeni kararları ekle.

## Faydalı komutlar
```bash
dotnet build
dotnet run --project Vetality.Web
dotnet ef migrations add <Ad> --project Vetality.Web --output-dir Data/Migrations
dotnet ef database update --project Vetality.Web
docker ps                       # PostgreSQL konteyneri çalışıyor mu?
```
