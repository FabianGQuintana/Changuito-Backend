namespace ChanguitoApp.Application.DTOs.ShoppingListItem
{
    public class ShoppingListItemResponseDto
    {
        public Guid Id { get; set; }
        public Guid ShoppingListId { get; set; }
        public Guid ProductId { get; set; }
        public string? ProductName { get; set; }
        public string? ProductBrand { get; set; }
        public string? UnitOfMeasurement { get; set; }
        public decimal Amount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastModifiedAt { get; set; }
    }
}
