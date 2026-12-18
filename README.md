# Vetality — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | B241200044 |
| **Ad Soyad** | Elif Nisa Tosun |
| **Ders Grubu** | A |
| **GitHub** | https://github.com/nisatosun/Vetality |

Sakarya Üniversitesi · Web Programlama Dersi · 2026-2027 Güz Dönemi Proje Ödevi

## Proje Hakkında

Vetality, bir veteriner kliniğinin hizmetlerini, veteriner hekimlerini, evcil hayvanların aşı ve muayene geçmişini ve hayvan sahiplerinin randevularını yöneten bir web uygulamasıdır.

- Hayvan sahipleri üye olup evcil hayvanlarını kaydeder, uygun hekim ve saati seçerek randevu alır.
- Veteriner hekimler kendi randevularını onaylar veya reddeder, muayene notu ve aşı kaydı girer.
- Admin; hizmetleri, hekimleri ve klinik bilgilerini yönetir.
- Uygulama, bir yapay zekâ asistanının (VS Code gibi) çağırabileceği araçlar sunan bir **MCP sunucusu** içerir.

## Kullanılan Teknolojiler

ASP.NET Core MVC (.NET 10) · C# · Entity Framework Core (Code First) · PostgreSQL · ASP.NET Core Identity · REST API · ModelContextProtocol.AspNetCore · Bootstrap 5 · jQuery

## Veritabanı Modeli

PostgreSQL üzerinde EF Core Code First ile oluşturulan 13 tablo (+ ASP.NET Core Identity tabloları). Temel ilişkiler:

```mermaid
erDiagram
    AspNetUsers ||--o{ Pets : "sahibidir"
    AspNetUsers ||--o| Veterinarians : "hekim hesabı"
    AspNetUsers ||--o{ McpAccessTokens : "MCP erişim token'ı"
    Veterinarians }o--o{ Specialties : "uzmanlık (ara tablo)"
    Veterinarians }o--o{ Services : "verebildiği hizmetler (ara tablo)"
    Veterinarians ||--o{ VeterinarianAvailabilities : "müsaitlik"
    Pets ||--o{ Vaccinations : "aşı kaydı"
    Pets ||--o{ Appointments : ""
    Veterinarians ||--o{ Appointments : ""
    Services ||--o{ Appointments : ""
    Appointments ||--o| ExaminationNotes : "muayene notu"
```

Kolonlar, anahtarlar ve silme davranışlarıyla ayrıntılı diyagram: [docs/ER.md](docs/ER.md)

## Ekran Görüntüleri

Görüntüler, demo verisiyle çalışan uygulamadan alınmıştır.

### Herkese açık

**Ana sayfa**

![Ana sayfa](docs/images/ekran-anonim-ana-sayfa.png)

### Üye

**Evcil Hayvanlarım**

![Evcil Hayvanlarım](docs/images/ekran-uye-hayvanlarim.png)

**Hayvan detayı:** aşı takvimi ve muayene geçmişi

![Hayvan detayı](docs/images/ekran-uye-hayvan-detay.png)

**Yeni randevu:** seçilen hizmet, hekim ve tarihe göre uygun saatler; dolu saatler seçilemez

![Yeni randevu formu](docs/images/ekran-uye-yeni-randevu.png)

**Randevularım**

![Randevularım](docs/images/ekran-uye-randevularim.png)

### Veteriner

**Günlük Programım:** hekimin kendi randevuları, onaylama ve reddetme

![Günlük Programım](docs/images/ekran-veteriner-gunluk-program.png)

**Tamamlanan randevu ve muayene notu**

![Randevu detayı ve muayene notu](docs/images/ekran-veteriner-randevu-detay.png)

### Admin

**Yönetim paneli**

![Yönetim paneli](docs/images/ekran-admin-ozet.png)

**Veteriner hekimler**

![Veteriner hekimler](docs/images/ekran-admin-hekimler.png)

**Tüm randevular**

![Tüm randevular](docs/images/ekran-admin-randevular.png)

## REST API

API, MVC sayfalarıyla aynı servis katmanını kullanır ve entity yerine DTO döndürür.

| Metot | Uç | Yetki | Açıklama | Durum kodları |
|---|---|---|---|---|
| GET | `/api/services` | Herkes | Aktif hizmetler | 200 |
| GET | `/api/veterinarians?specialtyId=&serviceId=` | Giriş yapmış | Aktif hekimler; uzmanlık ve hizmet filtresi isteğe bağlı | 200, 400, 401 |
| GET | `/api/availability?serviceId=&date=` | Giriş yapmış | Seçilen hizmet ve tarihte boş saati olan hekimler ve saatleri | 200, 400, 401 |
| GET | `/api/pets/{id}/vaccinations` | Hayvanın sahibi, o hayvanla randevusu olan hekim¹, Admin | Aşı geçmişi (`history`) ve yaklaşan aşılar (`upcoming`) | 200, 401, 404 |
| GET | `/api/appointments?status=&from=&to=` | Üye ve hekim kendi randevuları, Admin tümü | Randevu listesi; filtreler isteğe bağlı | 200, 400, 401 |
| GET | `/api/appointments/{id}` | Üye ve hekim kendi randevusu, Admin tümü | Randevu detayı | 200, 401, 404 |
| POST | `/api/appointments` | Üye, kendi hayvanına | "Bekliyor" durumunda randevu oluşturur | 201, 400, 401, 403, 404, 409, 415 |
| PATCH | `/api/appointments/{id}/status` | Üye ve hekim kendi randevusu, Admin tümü | Durum değiştirir; üye yalnızca iptal edebilir | 200, 400, 401, 404, 409, 415 |
| GET | `/api/reports/service-summary?from=&to=` | Admin | Hizmete göre tamamlanan randevu sayısı ve ciro | 200, 400, 401, 403 |

¹ Bekleyen, onaylanan veya tamamlanan randevu.

- **Kimlik doğrulama:** API, web sitesinin oturumunu kullanır. `/api/services` dışındaki uçlara, siteye giriş yapmış tarayıcı oturumunun cookie'siyle istek gönderilir. Aşağıdaki örneklerde cookie satırı gösterilmemiştir.
- **Hatalar:** girişsiz istek 401, yetkisiz rol 403, başkasına ait kayıt 404 alır. 400, 404 ve 409 cevapları `application/problem+json` biçiminde Türkçe açıklama içerir.
- **Tarih ve saat:** tarihler `yyyy-MM-dd`, randevu saati `yyyy-MM-ddTHH:mm` biçiminde, saat dilimi eki olmadan klinik saatiyle yazılır.

Denenebilecek hazır istekler: [Vetality.Web/Vetality.Web.http](Vetality.Web/Vetality.Web.http)

### Örnek istek ve cevaplar

Cevaplar çalışan uygulamadan alınmış, okunabilirlik için satırlara bölünmüştür. "…" kısaltılan yerleri gösterir.

**1. Aktif hizmetler** (giriş gerekmez)

```http
GET /api/services
```

```http
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8

[
  { "id": 20, "name": "Aşı", "description": null, "durationMinutes": 15, "price": 500.00 },
  { "id": 19, "name": "Muayene", "description": null, "durationMinutes": 30, "price": 750.00 },
  …
]
```

**2. Aşı hizmetini veren hekimler** (LINQ ile filtreleme)

```http
GET /api/veterinarians?serviceId=20
```

```http
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8

[
  {
    "id": 17, "firstName": "Deniz", "lastName": "Şahin", "title": "Veteriner Hekim",
    "specialties": ["Egzotik Hayvan"],
    "services": ["Aşı", "Muayene"]
  },
  {
    "id": 15, "firstName": "Zeynep", "lastName": "Demir", "title": "Veteriner Hekim",
    "specialties": ["Dermatoloji", "Küçük Hayvan"],
    "services": ["Aşı", "Muayene", "Tıraş ve Bakım"]
  }
]
```

**3. Pamuk'un aşı geçmişi ve yaklaşan aşıları** (üye, kendi hayvanı)

```http
GET /api/pets/28/vaccinations
```

```http
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8

{
  "petId": 28,
  "petName": "Pamuk",
  "history": [
    {
      "id": 25, "vaccineName": "Karma (FVRCP)", "administeredDate": "2025-12-22",
      "nextDoseDate": "2026-12-22", "veterinarianName": "Zeynep Demir", "notes": null
    },
    {
      "id": 26, "vaccineName": "Kuduz", "administeredDate": "2025-11-03",
      "nextDoseDate": "2026-11-03", "veterinarianName": null, "notes": null
    }
  ],
  "upcoming": [
    {
      "id": 25, "vaccineName": "Karma (FVRCP)", "administeredDate": "2025-12-22",
      "nextDoseDate": "2026-12-22", "veterinarianName": "Zeynep Demir", "notes": null
    }
  ]
}
```

**4. Randevu oluşturma** (üye)

```http
POST /api/appointments
Content-Type: application/json

{
  "petId": 28,
  "serviceId": 19,
  "veterinarianId": 15,
  "startTime": "2026-12-21T10:00",
  "ownerNote": "API ile alındı"
}
```

```http
HTTP/1.1 201 Created
Content-Type: application/json; charset=utf-8
Location: http://localhost:5005/api/appointments/160

{
  "id": 160,
  "petId": 28,
  "petName": "Pamuk",
  "serviceName": "Muayene",
  "veterinarianName": "Zeynep Demir",
  "startTime": "2026-12-21T10:00:00",
  "endTime": "2026-12-21T10:30:00",
  "durationMinutes": 30,
  "price": 750.00,
  "status": "Pending",
  "ownerNote": "API ile alındı",
  "rejectionReason": null,
  "examinationNote": null
}
```

Aynı istek ikinci kez gönderildiğinde saat dolu olduğu için randevu oluşmaz, cevap çakışmanın nedenini açıklar:

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json; charset=utf-8

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "İşlem şu anda yapılamıyor.",
  "status": 409,
  "detail": "Hekimin 10:00–10:30 arasında başka bir randevusu var. Hizmet süresi (30 dk) çakışma hesabına dahildir.",
  "traceId": "…"
}
```

**5. Hizmete göre randevu sayısı ve ciro** (Admin)

```http
GET /api/reports/service-summary
```

```http
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8

{
  "from": null,
  "to": null,
  "rows": [
    { "serviceId": 22, "serviceName": "Diş Temizliği", "appointmentCount": 1, "revenue": 2000.00 },
    { "serviceId": 19, "serviceName": "Muayene", "appointmentCount": 2, "revenue": 1500.00 },
    { "serviceId": 20, "serviceName": "Aşı", "appointmentCount": 2, "revenue": 1000.00 }
  ],
  "totalCount": 5,
  "totalRevenue": 4500.00
}
```

## MCP Sunucusu

Uygulama, `http://localhost:5005/mcp` adresinde (Streamable HTTP) bir yapay zekâ asistanının çağırabileceği araçlar sunar. Araçlar, MVC sayfaları ve REST API ile aynı servis katmanını kullanır; randevu kuralları ve çakışma kontrolü orada, tek yerdedir.

### Araçlar

| Araç | Parametreler | Ne döndürür? | Veri yazar mı? |
|---|---|---|---|
| `hizmetleri_listele` | – | Randevu alınabilen hizmetler: Id, ad, açıklama, süre, ücret | Hayır |
| `uygun_saatler` | `hizmetId`, `tarih` (`yyyy-MM-dd`) | O gün boş saati olan hekimler ve randevu başlangıç saatleri | Hayır |
| `asi_takvimi` | `hayvanAdi` | Kullanıcının kendi hayvanının aşı geçmişi ve yaklaşan aşıları | Hayır |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `baslangic` (`yyyy-MM-ddTHH:mm`) | Oluşan "Bekliyor" durumundaki randevu; alınamazsa nedeni (ör. çakışma) | **Evet** |

### Yetkilendirme

- Üye, sitedeki **MCP Tokenlarım** sayfasında (`/McpTokens`) kişisel bir erişim token'ı oluşturur. Token yalnızca bir kez gösterilir, veritabanında yalnızca SHA-256 özeti saklanır; üye token'ı istediği zaman iptal edebilir.
- İstemci her istekte `Authorization: Bearer <token>` başlığını gönderir.
- Araçlar kullanıcıyı token'dan belirler ve yalnızca o üyenin hayvanları ve randevularıyla çalışır. Kullanıcı bilgisi hiçbir araçta parametre değildir.
- Token yoksa, geçersizse, iptal edilmişse veya süresi dolmuşsa cevap **401**, token üye rolünde olmayan bir kullanıcıya aitse **403** olur.

### MCP Inspector ile deneme

```bash
npx @modelcontextprotocol/inspector
```

Açılan sayfada:

1. Transport: **Streamable HTTP**
2. URL: `http://localhost:5005/mcp`
3. Server Settings → Custom Headers: `Authorization` = `Bearer <token>`
4. Bağlandıktan sonra **Tools** sekmesinden araç seçilip çalıştırılır.

**Araç listesi ve `hizmetleri_listele` sonucu**

![MCP Inspector: araç listesi](docs/images/mcp-inspector-tools.png)

**`asi_takvimi`:** Pamuk'un aşı geçmişi ve yaklaşan aşısı

![MCP Inspector: asi_takvimi](docs/images/mcp-inspector-asi-takvimi.png)

**`randevu_olustur`:** "Bekliyor" (`Pending`) durumunda oluşan randevu

![MCP Inspector: randevu_olustur](docs/images/mcp-inspector-randevu.png)

### VS Code ile kullanım

Proje klasöründe `.vscode/mcp.json` dosyası oluşturulur. Token dosyaya yazılmaz, sunucu başlatılırken VS Code tarafından sorulur:

```json
{
  "inputs": [
    { "type": "promptString", "id": "vetality-token", "description": "Vetality MCP token'ı", "password": true }
  ],
  "servers": {
    "vetality": {
      "type": "http",
      "url": "http://localhost:5005/mcp",
      "headers": { "Authorization": "Bearer ${input:vetality-token}" }
    }
  }
}
```

## Çalıştırma

Gerekenler: .NET 10 SDK ve Docker. Komutlar macOS/Linux terminalinde, proje kök klasöründe çalıştırılır.

**1.** Veritabanı için bir parola belirleyin. Komut parolayı ekrana yazmadan bekler; yazıp Enter'a basın:

```bash
read -rs POSTGRES_PASSWORD
```

**2.** PostgreSQL'i Docker'da başlatın ve bağlantı dizesini User Secrets'a kaydedin (aynı terminalde):

```bash
export POSTGRES_PASSWORD
docker run -d --name vetality-postgres --restart unless-stopped -e POSTGRES_USER=vetality -e POSTGRES_DB=vetality -e POSTGRES_PASSWORD -p 5433:5432 -v vetality-pgdata:/var/lib/postgresql/data postgres:17
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5433;Database=vetality;Username=vetality;Password=$POSTGRES_PASSWORD" --project Vetality.Web
unset POSTGRES_PASSWORD
```

**3.** Uygulamayı çalıştırın ve http://localhost:5005 adresini açın:

```bash
dotnet run --project Vetality.Web
```

Tablolar ve demo verisi ilk açılışta otomatik oluşur (Development ortamı).

## Demo

| Rol | Ad | E-posta | Şifre |
|---|---|---|---|
| Admin | Vetality Admin | `b241200044@sakarya.edu.tr` | `sau` |
| Üye | Ayşe Yılmaz | `ayse.yilmaz@example.com` | `Demo.1234` |
| Üye | Mehmet Kaya | `mehmet.kaya@example.com` | `Demo.1234` |
| Veteriner | Zeynep Demir | `zeynep.demir@example.com` | `Demo.1234` |
| Veteriner | Can Arslan | `can.arslan@example.com` | `Demo.1234` |
| Veteriner | Deniz Şahin | `deniz.sahin@example.com` | `Demo.1234` |

- Üye ve hekim hesapları ile örnek hizmet, hayvan, aşı ve randevular yalnızca Development ortamında oluşur.
- Demo hayvan ve hekimlerinin fotoğrafı yoktur; fotoğraflar hayvan ve hekim formlarından yüklenir.
- Demo randevuların tarihleri, oluşturuldukları güne göre belirlenir. Tarihleri güncellemek için bütün randevuları ve muayene notlarını silen aşağıdaki komut çalıştırılır, ardından uygulama Development ortamında yeniden başlatılır:

```bash
docker exec vetality-postgres psql -U vetality -d vetality -c 'DELETE FROM "ExaminationNotes"; DELETE FROM "Appointments"'
```
