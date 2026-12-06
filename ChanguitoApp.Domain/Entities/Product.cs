using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace ChanguitoApp.Domain.Entities
{
    public class Product : BaseEntity
    {
        public required string Image {  get; set; }
        public  string? Description { get; set; }
        public required string unit_of_measurement { get; set; }
        public required string Name { get; set; }
        public required string Brand { get; set; }

        //Fk
        public Category Category { get; set; } = null!;
        
        //Navigation Property
        public ICollection<Price> Prices { get; set; } = new List<Price>();
        public ICollection<ShoppingListItem> ShoppingListItems { get; private set; }
            = new List<ShoppingListItem>();

        public ICollection<ProductCustomCategory> CustomCategories { get; private set; }
            = new List<ProductCustomCategory>();
    }
}
