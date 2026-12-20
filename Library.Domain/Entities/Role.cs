namespace Library.Api.Entities;

public class Role
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;

    public ICollection<StaffUser> StaffUsers { get; set; } = new List<StaffUser>();
}
