using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Domain.Entities
{
    public class ShoppingListItem : BaseEntity
    {
        public required decimal Amount { get;  set; }

        // Fk
        public Guid ShoppingListId { get; set; }
        public Guid ProductId { get; set; }

        //Navigation Property
        public ShoppingList ShoppingList { get; set; } = null!;

        public Product Product { get; set; } = null!;
    }
}
