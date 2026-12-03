using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Data;

// Single DbContext of the application. Inherits Identity tables (AspNetUsers, AspNetRoles ...)
// so that Pet.OwnerId and Veterinarian.UserId are real foreign keys from the first migration (D36).
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<ClinicInfo> ClinicInfos => Set<ClinicInfo>();
    public DbSet<ClinicWorkingHour> ClinicWorkingHours => Set<ClinicWorkingHour>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianSpecialty> VeterinarianSpecialties => Set<VeterinarianSpecialty>();
    public DbSet<VeterinarianServiceOffering> VeterinarianServiceOfferings => Set<VeterinarianServiceOffering>();
    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities => Set<VeterinarianAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<Vaccination> Vaccinations => Set<Vaccination>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ExaminationNote> ExaminationNotes => Set<ExaminationNote>();
    public DbSet<McpAccessToken> McpAccessTokens => Set<McpAccessToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Must run first: configures the Identity tables and their keys.
        base.OnModelCreating(builder);

        // Picks up every IEntityTypeConfiguration<T> class in Data/Configurations.
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
