using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Domain.Entities
{
    public class ShoppingList : BaseEntity
    {
        public required string NameList { get;  set; }

        public required decimal ReferencePrice { get;  set; }

        //Fk
        public User User { get; set; } = null!;

        // Navigation Property
        public ICollection<ShoppingListItem> Items { get;  set; }
            = new List<ShoppingListItem>();
    }
}
