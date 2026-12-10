using ChanguitoApp.Domain.Enums;

namespace ChanguitoApp.Application.DTOs.Role
{
    public class RoleResponseDto
    {
        public Guid Id { get; set; }
        public UserRole NameRol { get; set; }
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastModifiedAt { get; set; }
    }
}
