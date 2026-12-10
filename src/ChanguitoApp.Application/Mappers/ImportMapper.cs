using ChanguitoApp.Application.DTOs.Import;
using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Mappers
{
    /// <summary>
    /// Conversiones manuales de las entidades de importación a sus DTOs.
    /// </summary>
    public static class ImportMapper
    {
        public static ImportRunResponseDto ToDto(this ImportRun entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new ImportRunResponseDto
            {
                Id = entity.Id,
                Source = entity.Source,
                StartedAt = entity.StartedAt,
                FinishedAt = entity.FinishedAt,
                RunStatus = entity.RunStatus.ToString(),
                SourceVersion = entity.SourceVersion,
                RetailsRead = entity.RetailsRead,
                RetailsCreated = entity.RetailsCreated,
                RowsRead = entity.RowsRead,
                RowsSkipped = entity.RowsSkipped,
                ProductsCreated = entity.ProductsCreated,
                PricesCreated = entity.PricesCreated,
                PricesUnchanged = entity.PricesUnchanged,
                Unmatched = entity.Unmatched,
                ErrorMessage = entity.ErrorMessage
            };
        }

        public static List<ImportRunResponseDto> ToDtoList(this IEnumerable<ImportRun> entities)
        {
            ArgumentNullException.ThrowIfNull(entities);
            return entities.Select(ToDto).ToList();
        }

        public static UnmatchedRetailProductDto ToUnmatchedDto(this RetailProduct entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new UnmatchedRetailProductDto
            {
                Id = entity.Id,
                RetailId = entity.RetailId,
                RetailName = entity.Retail?.Name ?? string.Empty,
                ExternalId = entity.ExternalId,
                Ean = entity.Ean,
                RawName = entity.RawName,
                RawBrand = entity.RawBrand,
                RawQuantity = entity.RawQuantity,
                RawUnit = entity.RawUnit,
                RawPrice = entity.RawPrice,
                LastSeenAt = entity.LastSeenAt
            };
        }
    }
}
