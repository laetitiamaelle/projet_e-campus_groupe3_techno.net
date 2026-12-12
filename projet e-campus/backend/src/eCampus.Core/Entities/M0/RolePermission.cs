namespace eCampus.Core.Entities.M0;

public class RolePermission
{
    public string RoleId { get; set; } = null!;
    public Role? Role { get; set; }

    public int PermissionId { get; set; }
    public Permission? Permission { get; set; }
}