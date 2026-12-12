namespace EHealth.Lab.Models;

// Sign-in credentials of a staff member, kept apart from the staff record and linked to it by StaffId: the
// login and the password hash (PBKDF2, as PasswordHasher makes it). No endpoint returns them.
public class LabStaffCredential
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StaffId { get; set; }
    public string Login { get; set; } = default!;
    public string PasswordHash { get; set; } = default!;
}
