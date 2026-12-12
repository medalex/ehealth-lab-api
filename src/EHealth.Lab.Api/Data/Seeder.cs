using EHealth.Lab.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EHealth.Lab.Data;

public static class Seeder
{
    public static void Seed(AppDbContext db)
    {
        // No lab results are seeded — they are entered live during the demo (Lab app),
        // each published to the DKG at that point.
    }

    public const string PasswordConfigKey = "SeedStaffPassword";

    // The lab's staff and their sign-in credentials, every one with the same demo password
    // (SeedStaffPassword, default "demo").
    public static void SeedStaff(AppDbContext db, IConfiguration config)
    {
        CreateStaffTables(db);
        if (db.LabStaff.Any()) return;

        (Guid Id, string FirstName, string LastName, string Role, string Login)[] staff =
        [
            (Guid.Parse("00000000-0000-0000-0003-000000000001"), "Emma", "Brown", "Lab technician", "e.brown"),
            (Guid.Parse("00000000-0000-0000-0003-000000000002"), "Daniel", "Clark", "Lab manager", "d.clark"),
        ];
        var password = config[PasswordConfigKey] ?? "demo";
        var hasher = new PasswordHasher<LabStaffCredential>();
        foreach (var s in staff)
        {
            db.LabStaff.Add(new LabStaff { Id = s.Id, FirstName = s.FirstName, LastName = s.LastName, Role = s.Role });
            var credential = new LabStaffCredential { StaffId = s.Id, Login = s.Login };
            credential.PasswordHash = hasher.HashPassword(credential, password);
            db.LabStaffCredentials.Add(credential);
        }
        db.SaveChanges();
    }

    // EnsureCreated makes the tables only in a new database file; in a file made before the staff came,
    // their tables are made here, as EnsureCreated makes them (see AppDbContext).
    private static void CreateStaffTables(AppDbContext db) => db.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS "LabStaff" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_LabStaff" PRIMARY KEY,
            "FirstName" TEXT NOT NULL,
            "LastName" TEXT NOT NULL,
            "Role" TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS "LabStaffCredentials" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_LabStaffCredentials" PRIMARY KEY,
            "StaffId" TEXT NOT NULL,
            "Login" TEXT NOT NULL,
            "PasswordHash" TEXT NOT NULL,
            CONSTRAINT "FK_LabStaffCredentials_LabStaff_StaffId" FOREIGN KEY ("StaffId") REFERENCES "LabStaff" ("Id") ON DELETE CASCADE
        );
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_LabStaffCredentials_Login" ON "LabStaffCredentials" ("Login");
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_LabStaffCredentials_StaffId" ON "LabStaffCredentials" ("StaffId");
        """);
}
