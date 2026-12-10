namespace ChanguitoApp.Application.DTOs.ShoppingList
{
    public class CreateShoppingListDto
    {
        public string NameList { get; set; } = string.Empty;
        public decimal ReferencePrice { get; set; }
    }
}
