# Gereksinimler — Web Programlama Proje Ödevi 2026-2027 Güz

Kaynak: ders proje ödevi PDF'i. Bu dosya PDF'teki **zorunlu** maddelerin kodlanmış özetidir.
Kodlar (F1, S2 ...) `PROJECT_STATUS.md` ve oturum promptlarında referans olarak kullanılır.

## Konu
ASP.NET Core MVC ile Veteriner Kliniği Randevu ve Hasta Takip Sistemi. Uygulama ayrıca bir yapay zekâ
asistanının çağırabileceği araçlar sunan bir **MCP sunucusu** içerir (ör. "Pamuk'un bir sonraki aşısı ne zaman?").

## F — Fonksiyonel gereksinimler

### Klinik
- **F1** Klinik bilgileri ve çalışma saatleri tanımlanabilir. (Tek klinik kabul ediliyor.)
- **F2** Hizmetler (muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım vb.) **süre ve ücretleriyle** tanımlanabilir.

### Veteriner hekim
- **F3** Klinikteki veteriner hekimler sisteme tanımlanabilir.
- **F4** Her hekimin uzmanlık alanları (küçük hayvan, egzotik hayvan, cerrahi, dermatoloji vb.) belirtilebilir.
- **F5** Her hekimin verebildiği hizmetler belirtilebilir.
- **F6** Hekimlerin müsaitlik saatleri tanımlanır; hayvan sahipleri **yalnızca bu aralıklara** randevu alabilir.

### Hayvan sahibi ve evcil hayvan
- **F7** Hayvan sahipleri üye olabilir ve **birden fazla** evcil hayvan kaydedebilir.
- **F8** Her hayvanın türü, ırkı, doğum tarihi ve kilosu tutulur. (Fotoğraf isteğe bağlı — projede **yapılacak**.)
- **F9** Her hayvanın aşı kayıtları tutulur: aşı adı, yapıldığı tarih, bir sonraki doz tarihi.
- **F10** Tamamlanan her randevu için hekim bir **muayene notu** girebilir.

### Randevu
- **F11** Hayvan sahibi; evcil hayvanını, hizmeti ve uygun hekimi seçerek randevu alır.
- **F12** Randevu saati hekimin müsaitliği ve önceki randevular dikkate alınarak uygun değilse sistem **kullanıcıyı uyarır**. **Hizmet süresi çakışma hesabına dahil edilir.**
- **F13** Randevu detayları saklanır: hizmet, süre, ücret, hekim, evcil hayvan, tarih/saat.
- **F14** Onay mekanizması: randevu **"Bekliyor"** durumunda oluşur; **Admin veya ilgili veteriner** onaylar ya da reddeder.

### REST API (Raporlama)
- **F15** Projenin en az bir bölümünde REST API ile veritabanı iletişimi sağlanır.
- **F16** API üzerinden **LINQ ile filtreleme** en az bir modülde yapılır. PDF'teki örnekler:
  tüm hekimleri listeleme · belirli tarihte seçilen hizmet için uygun hekimler · bir hayvanın aşı geçmişi ve yaklaşan aşıları · hizmet türüne göre randevu sayısı ve ciro raporu.
- **F17** API **entity yerine DTO** döndürür ve doğru HTTP durum kodlarını (200, 201, 400, 404 vb.) kullanır.

### MCP
- **F18** Claude Desktop, VS Code vb. bir yapay zekâ asistanının çağırabileceği MCP sunucusu; **en az 3 araç**, **en az biri veri yazan**. PDF örnekleri:
  `uygun_saatler(hizmetId, tarih)` · `asi_takvimi(hayvanAdi)` · `randevu_olustur(...)` ("Bekliyor" oluşturur; çakışma varsa nedenini açıklar).
- **F19** MCP araçları MVC sayfaları ve REST API ile **aynı servis katmanını** kullanır (iş kuralları tek yerde).
- **F20** MCP ucu **yetkilendirme ile korunur**; araçlar yalnızca ilgili kullanıcının verisini döndürür.
- Not: Resmî `ModelContextProtocol.AspNetCore` paketi kullanılabilir; test için MCP Inspector yeterlidir, ücretli API gerekmez.

## S — Sistem gereksinimleri ("Projeden Beklenenler")
- **S1** Uygulamada front-end bulunmalı.
- **S2** Tüm temel varlıklar için tam **CRUD**: Hizmet, Veteriner, Evcil Hayvan, Aşı Kaydı, Randevu. (Klinik CRUD yalnızca çoklu klinikte zorunlu.)
- **S3** Validation hem **istemci** hem **sunucu** tarafında.
- **S4** Admin paneli.
- **S5** Kullanıcı kayıt / üye olma sayfası.
- **S6** Rol bazlı yetkilendirme, en az 3 rol: **Admin**, **Veteriner** (kendi randevularını onaylar/reddeder, muayene notu girer), **Üye** (hayvan sahibi).
- **S7** Admin hesabı: `b241200044@sakarya.edu.tr` / Şifre: `sau`
- **S8** Authorization doğru uygulanmalı: bir üye adres çubuğunda **id değiştirerek** başka üyenin hayvanını veya randevusunu **görememeli**.
- **S9** Veritabanındaki verilerden **LINQ** sorguları kullanan en az bir API hizmeti.
- **S10** Teknolojiler: ASP.NET Core MVC (.NET 10 LTS), C#, SQL Server/PostgreSQL/SQLite, EF Core (Code First, Migration), LINQ, ASP.NET Core Identity, ModelContextProtocol.AspNetCore, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery.

## G — GitHub
- **G1** Herkese açık GitHub deposu; **ilk commit'te README.md** (kısa proje açıklaması).
- **G2** Düzenli commit; **en az 10 farklı günde 10 farklı commit** yoksa bu kısımdan puan yok.
- **G3** Bağlantı dizesi parolaları ve API anahtarları depoya konmaz.

## R — Rapor (README.md)
- **R1** README'nin en başında: proje başlığı · öğrenci numarası, adı soyadı · ders grubu · GitHub bağlantısı.
- **R2** README içeriği: projeyi tanıtma · veritabanı modeli (**ER diyagramı**) · **ekran görüntüleri** · **REST API uçları ve örnek istek/cevap** · **MCP araçları ve bir MCP istemcisinden çağrılmalarının ekran görüntüsü**.
- Ayrı rapor dosyası istenmez; rapor = kök dizindeki README.md.

## T — Teslim
- **T1** SABİS'e yalnızca 3 satırlık bir **.txt** yüklenir: 1) öğrenci no 2) ad soyad 3) GitHub repo adresi.
- **T2** Son yükleme tarihinden sonra GitHub deposunda **değişiklik yapılmaz**.
- **T3** Son hafta yüz yüze sunum. **Sunumda açıklanamayan kod puan almaz.**
- Kopya/benzer projeler DZ notu alır.
