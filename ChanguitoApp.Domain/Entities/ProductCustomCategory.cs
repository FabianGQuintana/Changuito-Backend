using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Domain.Entities
{
    public class ProductCustomCategory : BaseEntity
    {
        // Fk

        public CustomCategory CustomCategory { get; set; } = null!;

        public Product Product { get; set; } = null!;
    }
}
