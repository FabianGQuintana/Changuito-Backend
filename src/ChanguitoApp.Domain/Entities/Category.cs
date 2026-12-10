using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Domain.Entities
{
    public class Category : BaseEntity
    {
        public required string Name { get; set; }
        public string? Description { get; set; }

        //Navigation Property
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
