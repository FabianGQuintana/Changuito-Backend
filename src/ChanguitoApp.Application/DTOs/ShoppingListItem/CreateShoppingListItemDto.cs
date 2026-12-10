namespace ChanguitoApp.Application.DTOs.ShoppingListItem
{
    public class CreateShoppingListItemDto
    {
        public Guid ShoppingListId { get; set; }
        public Guid ProductId { get; set; }
        public decimal Amount { get; set; }
    }
}
