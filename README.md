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
- Uygulama, bir yapay zekâ asistanının (Claude Desktop, VS Code vb.) çağırabileceği araçlar sunan bir **MCP sunucusu** içerir.

## Kullanılan Teknolojiler

ASP.NET Core MVC (.NET 10) · C# · Entity Framework Core (Code First) · PostgreSQL · ASP.NET Core Identity · REST API · ModelContextProtocol.AspNetCore · Bootstrap 5 · jQuery

## Veritabanı Modeli

PostgreSQL üzerinde EF Core Code First ile oluşturulan 12 tablo (+ ASP.NET Core Identity tabloları). Temel ilişkiler:

```mermaid
erDiagram
    AspNetUsers ||--o{ Pets : "sahibidir"
    AspNetUsers ||--o| Veterinarians : "hekim hesabı"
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

> 🚧 Proje geliştirme aşamasındadır. Bu dosya proje ilerledikçe güncellenecektir.
