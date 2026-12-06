using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Domain.Entities
{
    public class ProductCustomCategory : BaseEntity
    {
        // Fk
        public Guid CustomCategoryId { get; set; }
        public CustomCategory CustomCategory { get; set; } = null!;

        public Guid ProductId { get; set; } 
        public Product Product { get; set; } = null!;
    }
}
