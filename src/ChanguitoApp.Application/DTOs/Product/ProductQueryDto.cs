namespace ChanguitoApp.Application.DTOs.Product
{
    /// <summary>Filtros opcionales de GET /api/products (sin filtros devuelve todo el catálogo).</summary>
    public class ProductQueryDto
    {
        /// <summary>Texto parcial en el nombre del producto (o EAN exacto).</summary>
        public string? Search { get; set; }

        /// <summary>Texto parcial en la marca.</summary>
        public string? Brand { get; set; }

        /// <summary>Productos de una categoría puntual.</summary>
        public Guid? CategoryId { get; set; }

        /// <summary>Solo los productos que siguen en "Sin categorizar" (por ejemplo, los cargados por SEPA).</summary>
        public bool UncategorizedOnly { get; set; }
    }
}
