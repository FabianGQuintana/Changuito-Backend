namespace ChanguitoApp.Application.Interfaces.Repositories
{
    /// <summary>
    /// Criterios opcionales para filtrar productos en consultas y operaciones masivas.
    /// Los criterios presentes se combinan con AND.
    /// </summary>
    public sealed record ProductFilter
    {
        /// <summary>Texto parcial en el nombre (o EAN exacto).</summary>
        public string? Search { get; init; }

        /// <summary>Texto parcial en la marca.</summary>
        public string? Brand { get; init; }

        /// <summary>Categoría puntual.</summary>
        public Guid? CategoryId { get; init; }

        /// <summary>Lista explícita de productos.</summary>
        public IReadOnlyCollection<Guid>? Ids { get; init; }
    }

    /// <summary>Datos mínimos de un producto para clasificarlo por reglas.</summary>
    public sealed record ProductClassificationCandidate(Guid Id, string Name, string Brand);

    /// <summary>Un producto ya categorizado, como ejemplo para aprender.</summary>
    public sealed record ProductCategorySample(string Name, string Brand, string CategoryName);

    /// <summary>Cuántos productos de una marca hay en una categoría.</summary>
    public sealed record BrandCategoryCount(string Brand, string CategoryName, int Count);
}
