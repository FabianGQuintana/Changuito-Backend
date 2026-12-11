using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Domain.Entities
{
    public class CustomCategory : BaseEntity
    {
        public required string Name { get;  set; }

        // Fk
        public Guid UserId { get; set; }
        public User User { get; set; } = null!;

        // Navigation Property
        public ICollection<ProductCustomCategory> Products { get; private set; }
            = new List<ProductCustomCategory>();
    }
}
