using ChanguitoApp.Domain.Enums;

namespace ChanguitoApp.Application.DTOs.Role
{
    public class UpdateRoleDto
    {
        public UserRole NameRol { get; set; }
        public string? Description { get; set; }
    }
}
