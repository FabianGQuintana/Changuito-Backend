using ChanguitoApp.Domain.Enums;

namespace ChanguitoApp.Application.DTOs.Role
{
    public class CreateRoleDto
    {
        public UserRole NameRol { get; set; }
        public string? Description { get; set; }
    }
}
