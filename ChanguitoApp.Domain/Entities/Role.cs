using System;
using ChanguitoApp.Domain.Enums;

namespace ChanguitoApp.Domain.Entities
{
    public class Role : BaseEntity
    {
        public required UserRole NameRol {  get; set; }
        public string? Description { get; set; }

        public ICollection<User> Users { get; set; } = new List<User>();
    }
}
