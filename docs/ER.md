# Veritabanı Modeli (ER Diyagramı) — Vetality

> Kaynak: `Vetality.Web/Models/Entities` + `Data/Configurations` (EF Core Code First).
> Migration'lar: `20261130204214_InitialCreate`, `20261203184330_AddMcpAccessToken`, `20261217161916_AddVeterinarianPhotoAndTokenLastUsed`.
> Tablo adları veritabanındaki adlardır. Identity tablolarından yalnızca kullanıcı ve rol tabloları gösterilmiştir.

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : "rol atanır"
    AspNetRoles ||--o{ AspNetUserRoles : "kullanıcıya verilir"
    AspNetUsers ||--o{ Pets : "sahibidir"
    AspNetUsers ||--o| Veterinarians : "hekim hesabı (1:1)"
    AspNetUsers ||--o{ McpAccessTokens : "MCP erişim token'ı"

    Veterinarians ||--o{ VeterinarianSpecialties : ""
    Specialties ||--o{ VeterinarianSpecialties : ""
    Veterinarians ||--o{ VeterinarianServiceOfferings : ""
    Services ||--o{ VeterinarianServiceOfferings : ""
    Veterinarians ||--o{ VeterinarianAvailabilities : "müsaitlik"

    Pets ||--o{ Vaccinations : "aşı kaydı"
    Veterinarians |o--o{ Vaccinations : "uygulayan (isteğe bağlı)"

    Pets ||--o{ Appointments : ""
    Veterinarians ||--o{ Appointments : ""
    Services ||--o{ Appointments : ""
    Appointments ||--o| ExaminationNotes : "muayene notu (1:1)"

    AspNetUsers {
        text Id PK
        varchar Email
        varchar UserName
        varchar PhoneNumber
        varchar FirstName
        varchar LastName
        timestamptz CreatedAt "UTC"
    }
    AspNetRoles {
        text Id PK
        varchar Name "Admin, Veteriner, Uye"
    }
    AspNetUserRoles {
        text UserId PK, FK
        text RoleId PK, FK
    }
    McpAccessTokens {
        int Id PK
        text UserId FK
        varchar Name
        varchar TokenHash UK "SHA-256 (64 hex), token değeri saklanmaz"
        timestamptz CreatedAt "UTC"
        timestamptz ExpiresAt "UTC, null = süresiz"
        timestamptz RevokedAt "UTC, null = iptal edilmedi"
        timestamptz LastUsedAt "UTC, null = hiç kullanılmadı (D120)"
    }
    ClinicInfos {
        int Id PK "her zaman 1 (CHECK)"
        varchar Name
        varchar Address
        varchar Phone
        varchar Email
        varchar Description "null olabilir"
    }
    ClinicWorkingHours {
        int Id PK "(int)DayOfWeek + 1"
        int DayOfWeek UK "0=Pazar ... 6=Cumartesi"
        time OpenTime "kapalı günde null"
        time CloseTime "kapalı günde null"
        boolean IsClosed
    }
    Services {
        int Id PK
        varchar Name
        varchar Description "null olabilir"
        int DurationMinutes
        numeric Price "10,2 ve >= 0"
        boolean IsActive "soft delete"
    }
    Specialties {
        int Id PK
        varchar Name UK
    }
    Veterinarians {
        int Id PK
        text UserId FK, UK
        varchar Title
        varchar Bio "null olabilir"
        varchar PhotoPath "null olabilir (D119)"
        boolean IsActive "soft delete"
    }
    VeterinarianSpecialties {
        int VeterinarianId PK, FK
        int SpecialtyId PK, FK
    }
    VeterinarianServiceOfferings {
        int VeterinarianId PK, FK
        int ServiceId PK, FK
    }
    VeterinarianAvailabilities {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek "aynı gün birden çok aralık"
        time StartTime
        time EndTime
    }
    Pets {
        int Id PK
        text OwnerId FK
        varchar Name
        varchar Species "Cat, Dog, Bird ..."
        varchar Breed "null olabilir"
        date BirthDate
        numeric WeightKg "5,2"
        varchar PhotoPath "null olabilir"
    }
    Vaccinations {
        int Id PK
        int PetId FK
        varchar VaccineName
        date AdministeredDate
        date NextDoseDate "null olabilir"
        int VeterinarianId FK "null olabilir"
        varchar Notes "null olabilir"
    }
    Appointments {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        timestamp StartTime "klinik yerel saati"
        timestamp EndTime "> StartTime"
        int DurationMinutes "snapshot"
        numeric Price "snapshot, 10,2 ve >= 0"
        varchar Status "Pending, Approved, ..."
        varchar OwnerNote "null olabilir"
        varchar RejectionReason "null olabilir"
        timestamptz CreatedAt "UTC"
        timestamptz DecidedAt "UTC, null olabilir"
    }
    ExaminationNotes {
        int Id PK
        int AppointmentId FK, UK
        varchar Diagnosis
        varchar Treatment "null olabilir"
        varchar Notes "null olabilir"
        timestamptz CreatedAt "UTC"
    }
```

## Silme davranışları

| İlişki | Davranış | Neden |
|---|---|---|
| Appointments → Pets / Veterinarians / Services | Restrict | Randevu geçmişi ve ciro raporu korunur; hekim ve hizmet soft delete edilir (D20) |
| ExaminationNotes → Appointments | Cascade | Not, randevunun parçasıdır (D20) |
| Vaccinations → Pets | Cascade | Aşı kaydı hayvanla birlikte silinir (D20) |
| Vaccinations → Veterinarians | Restrict | "Aşıyı kim yaptı" bilgisi korunur (D40) |
| VeterinarianSpecialties, VeterinarianServiceOfferings → her iki taraf | Cascade | Ara tablo yalnızca etikettir (D20) |
| VeterinarianAvailabilities → Veterinarians | Cascade | Hekime ait alt kayıt (D20) |
| Pets → AspNetUsers, Veterinarians → AspNetUsers | Restrict | Kullanıcı silmek tıbbi geçmişi silmemeli (D44) |
| McpAccessTokens → AspNetUsers | Cascade | Token'ın geçmiş değeri yoktur, kullanıcısı olmadan işe yaramaz (D52) |

## Notlar
- **Gösterilmeyen Identity tabloları:** AspNetUserClaims, AspNetRoleClaims, AspNetUserLogins, AspNetUserTokens (Identity'nin kendi tabloları; projede doğrudan kullanılmıyor).
- **Tekil tablolar:** `ClinicInfos` tek satırdır (`CHECK "Id" = 1`); `ClinicWorkingHours` haftanın 7 günü için birer satırdır. İkisi de migration ile gelir (D38).
- **Enum'lar** metin olarak saklanır (D32); `DayOfWeek` tam sayıdır (D39).
- **Tarih/saat türleri** için bkz. D29 ve D42.
