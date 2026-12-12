using EHealth.Lab.Data;
using EHealth.Lab.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EHealth.Lab.Endpoints;

// Sign-in of a staff member to the lab's own application: POST /auth/login {login, password} gives the access
// token for the /api endpoints (see UiAccessToken). An unknown login and a wrong password get the same 401.
public static class AuthEndpoints
{
    private static readonly PasswordHasher<LabStaffCredential> Hasher = new();

    // Checked when the login is unknown, so that the answer takes as long as for a known one.
    private static readonly string NoSuchPasswordHash = Hasher.HashPassword(new LabStaffCredential(), Guid.NewGuid().ToString());

    public static void Map(WebApplication app)
    {
        app.MapPost("/auth/login", async (LoginRequest req, AppDbContext db, UiSigningKey key, IConfiguration config) =>
            {
                var credential = string.IsNullOrEmpty(req.Login)
                    ? null
                    : await db.LabStaffCredentials.FirstOrDefaultAsync(c => c.Login == req.Login);
                var verified = Hasher.VerifyHashedPassword(credential ?? new LabStaffCredential(),
                    credential?.PasswordHash ?? NoSuchPasswordHash, req.Password ?? "");
                var staff = credential is not null && verified != PasswordVerificationResult.Failed
                    ? await db.LabStaff.FindAsync(credential.StaffId)
                    : null;
                if (staff is null)
                    return Results.Json(new { error = "invalid_credentials" }, statusCode: StatusCodes.Status401Unauthorized);

                var (token, expiresIn) = UiAccessToken.Issue(key, staff.Id, $"{staff.FirstName} {staff.LastName}", config);
                return Results.Ok(new
                {
                    accessToken = token,
                    tokenType = "Bearer",
                    expiresIn,
                    staff = new { staff.Id, staff.FirstName, staff.LastName, staff.Role },
                });
            })
            .WithTags("Sign-in");
    }

    public record LoginRequest(string? Login, string? Password);
}
