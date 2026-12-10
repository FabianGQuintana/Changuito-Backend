using ChanguitoApp.Application.DTOs.ShoppingListItem;

namespace ChanguitoApp.Application.DTOs.ShoppingList
{
    public class ShoppingListResponseDto
    {
        public Guid Id { get; set; }
        public string NameList { get; set; } = string.Empty;
        public decimal ReferencePrice { get; set; }
        public Guid UserId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastModifiedAt { get; set; }
        public List<ShoppingListItemResponseDto>? Items { get; set; }
    }
}
