namespace EHealth.Lab.Models;

// A member of the lab's staff, who signs in to the lab's own application (see LabStaffCredential).
public class LabStaff
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public string Role { get; set; } = default!;   // e.g. "Lab technician"
}
