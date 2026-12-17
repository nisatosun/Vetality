using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Vetality.Web.Authorization;
using Vetality.Web.Data;
using Vetality.Web.Models.Entities;

namespace Vetality.Web.Services;

public class AccountService(AppDbContext db, UserManager<ApplicationUser> userManager) : IAccountService
{
    public async Task<ServiceResult<ApplicationUser>> RegisterMemberAsync(
        string firstName, string lastName, string email, string password)
    {
        var user = new ApplicationUser
        {
            UserName = email,             // user name = e-mail (D46)
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            CreatedAt = DateTime.UtcNow   // Kind=Utc → timestamptz (D29, D42)
        };

        // Two database writes (user + role) must succeed or fail together; otherwise a
        // user without a role could be left behind. UserManager uses the same scoped
        // AppDbContext, so this transaction covers both writes (same pattern as D21).
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Password rules (D45) and unique e-mail (D46) are checked here by Identity.
        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
            return IdentityFailure(createResult);   // no commit → rolled back on dispose

        var roleResult = await userManager.AddToRoleAsync(user, Roles.Uye);
        if (!roleResult.Succeeded)
            return IdentityFailure(roleResult);     // no commit → the user row is rolled back too

        await transaction.CommitAsync();
        return ServiceResult<ApplicationUser>.Success(user);
    }

    // Subqueries instead of Include: only the shown columns are read, never the password hash.
    // AspNetUserRoles + AspNetRoles are Identity's tables; each user has one role here.
    public Task<List<UserSummary>> GetUsersAsync() =>
        db.Users
            .OrderBy(u => u.CreatedAt)
            .Select(u => new UserSummary(
                u.FirstName + " " + u.LastName,
                u.Email!,
                u.CreatedAt,
                db.UserRoles.Where(ur => ur.UserId == u.Id)
                    .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
                    .FirstOrDefault(),
                db.Pets.Count(p => p.OwnerId == u.Id),
                db.Veterinarians.Where(v => v.UserId == u.Id).Select(v => (int?)v.Id).FirstOrDefault()))
            .ToListAsync();

    // Identity errors → Validation with Turkish texts (TurkishIdentityErrorDescriber).
    // Distinct: an existing e-mail produces DuplicateUserName + DuplicateEmail with the same text.
    private static ServiceResult<ApplicationUser> IdentityFailure(IdentityResult result) =>
        ServiceResult<ApplicationUser>.Failure(
            ServiceErrorType.Validation,
            result.Errors.Select(e => e.Description).Distinct().ToArray());
}
