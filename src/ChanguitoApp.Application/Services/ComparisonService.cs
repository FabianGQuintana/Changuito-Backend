using System.Globalization;
using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.Comparison;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using FluentValidation;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Compara una lista de compras entre comercios: total por comercio, cuántos productos
    /// de la lista tiene cada uno y cuáles le faltan. Usa el último precio de cada producto
    /// en cada comercio y descarta los que el comercio dejó de informar.
    /// </summary>
    public class ComparisonService : IComparisonService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CompareListDto> _validator;
        private readonly ICurrentUserService _currentUser;

        public ComparisonService(
            IUnitOfWork unitOfWork,
            IValidator<CompareListDto> validator,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _validator = validator;
            _currentUser = currentUser;
        }

        public async Task<ComparisonResultDto> CompareShoppingListAsync(Guid shoppingListId, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var list = await _unitOfWork.ShoppingLists.GetByIdAsync(shoppingListId, ct)
                ?? throw NotFoundException.For("Lista de compras", shoppingListId);
            _currentUser.EnsureOwnerOrAdmin(list.UserId);

            var withItems = await _unitOfWork.ShoppingLists.GetByIdWithItemsAsync(shoppingListId, list.UserId, ct)
                ?? throw NotFoundException.For("Lista de compras", shoppingListId);

            var items = withItems.Items
                .Where(i => !i.IsDeleted)
                .Select(i => new CompareItemDto { ProductId = i.ProductId, Amount = i.Amount })
                .ToList();

            if (items.Count == 0)
                throw new Common.Exceptions.ValidationException("Items", "La lista de compras no tiene productos.");

            return await CompareItemsAsync(items, ct);
        }

        public async Task<ComparisonResultDto> CompareAsync(CompareListDto dto, CancellationToken ct = default)
        {
            // Libre, sin sesión (MVP): cualquiera puede comparar una lista armada en el momento
            await _validator.ValidateRequestAsync(dto, ct);
            return await CompareItemsAsync(dto.Items, ct);
        }

        private async Task<ComparisonResultDto> CompareItemsAsync(IEnumerable<CompareItemDto> requested, CancellationToken ct)
        {
            // Si un producto aparece dos veces se suman las cantidades
            var amounts = requested
                .GroupBy(i => i.ProductId)
                .ToDictionary(g => g.Key, g => g.Sum(i => i.Amount));
            var productIds = amounts.Keys.ToList();

            var products = (await _unitOfWork.Products.FindAsync(p => productIds.Contains(p.Id), ct))
                .ToDictionary(p => p.Id);

            var prices = await _unitOfWork.Prices.GetLatestByProductsAsync(productIds, ct);
            var discontinued = await _unitOfWork.RetailProducts.GetDiscontinuedPairsAsync(productIds, ct);

            var available = prices
                .Where(p => !discontinued.Contains((p.RetailId, p.ProductId)))
                .ToList();

            var retailIds = available.Select(p => p.RetailId).Distinct().ToList();
            var addresses = (await _unitOfWork.Addresses.FindAsync(a => retailIds.Contains(a.RetailId), ct))
                .GroupBy(a => a.RetailId)
                .ToDictionary(g => g.Key, g => g.First());

            string NameOf(Guid id) => products.TryGetValue(id, out var p) ? p.Name : "Producto no disponible";

            var total = productIds.Count;
            var retails = new List<RetailComparisonDto>();

            foreach (var group in available.GroupBy(p => p.RetailId))
            {
                var retail = group.First().Retail;
                var items = group
                    .Select(p => new ComparisonItemDto
                    {
                        ProductId = p.ProductId,
                        PriceId = p.Id,
                        ProductName = p.Product?.Name ?? NameOf(p.ProductId),
                        Brand = p.Product?.Brand,
                        Amount = amounts[p.ProductId],
                        UnitPrice = p.Value,
                        Presentation = p.Quantity,
                        Subtotal = decimal.Round(p.Value * amounts[p.ProductId], 2),
                        PriceDate = p.CreatedAt
                    })
                    .OrderBy(i => i.ProductName)
                    .ToList();

                var found = items.Select(i => i.ProductId).ToHashSet();
                addresses.TryGetValue(group.Key, out var address);

                retails.Add(new RetailComparisonDto
                {
                    RetailId = group.Key,
                    RetailName = retail?.Name ?? string.Empty,
                    Chain = retail?.Chain,
                    Latitude = ParseCoordinate(address?.Latitude),
                    Longitude = ParseCoordinate(address?.Longitude),
                    Address = address is null ? null : $"{address.StreetName} {address.RetailNumberStreet}".Trim(),
                    FoundProducts = items.Count,
                    TotalProducts = total,
                    CoveragePercent = decimal.Round(items.Count * 100m / total, 1),
                    IsComplete = items.Count == total,
                    Total = items.Sum(i => i.Subtotal),
                    Items = items,
                    Missing = productIds
                        .Where(id => !found.Contains(id))
                        .Select(id => new ComparisonMissingDto { ProductId = id, ProductName = NameOf(id) })
                        .ToList()
                });
            }

            retails = retails
                .OrderByDescending(r => r.FoundProducts)
                .ThenBy(r => r.Total)
                .ToList();

            return BuildResult(total, retails, productIds, NameOf);
        }

        private static ComparisonResultDto BuildResult(
            int total,
            List<RetailComparisonDto> retails,
            List<Guid> productIds,
            Func<Guid, string> nameOf)
        {
            var result = new ComparisonResultDto { TotalProducts = total, Retails = retails };

            var withSomething = retails.Where(r => r.FoundProducts > 0).ToList();
            var foundAnywhere = withSomething.SelectMany(r => r.Items.Select(i => i.ProductId)).ToHashSet();
            result.MissingEverywhere = productIds
                .Where(id => !foundAnywhere.Contains(id))
                .Select(id => new ComparisonMissingDto { ProductId = id, ProductName = nameOf(id) })
                .ToList();

            if (withSomething.Count == 0)
            {
                result.Warnings.Add("Ningún comercio tiene precios cargados para los productos de tu lista.");
                return result;
            }

            var bestComplete = retails.Where(r => r.IsComplete).OrderBy(r => r.Total).FirstOrDefault();
            var cheapest = withSomething.OrderBy(r => r.Total).First();
            var bestCoverage = retails.First(); // ya está ordenado por cobertura y total

            result.BestCompleteRetailId = bestComplete?.RetailId;
            result.CheapestRetailId = cheapest.RetailId;
            result.BestCoverageRetailId = bestCoverage.RetailId;

            if (bestComplete is null)
            {
                result.Warnings.Add(
                    $"Ningún comercio tiene toda tu lista. El más completo es {bestCoverage.RetailName}, " +
                    $"con {bestCoverage.FoundProducts} de {total} productos ({Money(bestCoverage.Total)}).");
            }

            if (!cheapest.IsComplete)
            {
                var missing = string.Join(", ", cheapest.Missing.Take(5).Select(m => m.ProductName));
                if (cheapest.Missing.Count > 5) missing += $" y {cheapest.Missing.Count - 5} más";

                result.Warnings.Add(
                    $"{cheapest.RetailName} es el más barato ({Money(cheapest.Total)}), pero solo tiene " +
                    $"{cheapest.FoundProducts} de {total} productos de tu lista. Le faltan: {missing}.");
            }

            if (result.MissingEverywhere.Count > 0)
            {
                result.Warnings.Add(
                    "Estos productos no están en ningún comercio: " +
                    string.Join(", ", result.MissingEverywhere.Select(m => m.ProductName)) + ".");
            }

            return result;
        }

        private static string Money(decimal value)
            => value.ToString("C2", CultureInfo.GetCultureInfo("es-AR"));

        private static double? ParseCoordinate(string? value)
            => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;
    }
}
