using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class Role
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;

    public ICollection<StaffUser> StaffUsers { get; set; } = new List<StaffUser>();
}
