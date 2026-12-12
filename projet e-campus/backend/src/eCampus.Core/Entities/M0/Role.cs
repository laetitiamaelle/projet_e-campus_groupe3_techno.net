using Microsoft.AspNetCore.Identity;

namespace eCampus.Core.Entities.M0;

public class Role : IdentityRole<string>
{
    public Role() : base()
    {
        Id = Guid.NewGuid().ToString();
    }

    public string? Description { get; set; }

    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}