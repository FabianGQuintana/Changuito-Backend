namespace ChanguitoApp.Application.DTOs.Product
{
    /// <summary>
    /// Cambia la categoría de muchos productos a la vez: por lista de Ids y/o por filtro
    /// (nombre, marca, solo sin categorizar). Con DryRun solo informa cuántos coinciden.
    /// </summary>
    public class BulkCategorizeProductsDto
    {
        /// <summary>Categoría destino.</summary>
        public Guid CategoryId { get; set; }

        /// <summary>Productos puntuales a mover (por ejemplo, selección múltiple en el panel).</summary>
        public List<Guid>? ProductIds { get; set; }

        /// <summary>Texto parcial en el nombre (ej. "galletit").</summary>
        public string? NameContains { get; set; }

        /// <summary>Texto parcial en la marca.</summary>
        public string? Brand { get; set; }

        /// <summary>Limita la operación a los productos que siguen en "Sin categorizar".</summary>
        public bool OnlyUncategorized { get; set; }

        /// <summary>Si es true no modifica nada: solo devuelve cuántos productos coinciden.</summary>
        public bool DryRun { get; set; }
    }

    public class BulkCategorizeResultDto
    {
        public bool DryRun { get; set; }
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public int Matched { get; set; }
        public int Updated { get; set; }
    }

    public class AutoCategorizeResultDto
    {
        public bool DryRun { get; set; }
        public int Evaluated { get; set; }
        public int Categorized { get; set; }

        /// <summary>De los categorizados, cuántos se resolvieron por la marca y no por una regla.</summary>
        public int InferredByBrand { get; set; }

        /// <summary>De los categorizados, cuántos se resolvieron por palabras del nombre.</summary>
        public int InferredByWords { get; set; }

        public int StillUncategorized { get; set; }
        public List<AutoCategorizeGroupDto> ByCategory { get; set; } = new();
    }

    public class AutoCategorizeGroupDto
    {
        public string CategoryName { get; set; } = string.Empty;
        public bool CategoryExists { get; set; }
        public int Count { get; set; }
        public int InferredByBrand { get; set; }
        public int InferredByWords { get; set; }
        public List<string> Samples { get; set; } = new();
    }
}
