namespace ChanguitoApp.Application.DTOs.Comparison
{
    /// <summary>Lista ad hoc para comparar sin guardarla.</summary>
    public class CompareListDto
    {
        public List<CompareItemDto> Items { get; set; } = new();
    }

    public class CompareItemDto
    {
        public Guid ProductId { get; set; }
        public decimal Amount { get; set; } = 1;
    }

    /// <summary>Resultado de comparar una lista de compras entre todos los comercios.</summary>
    public class ComparisonResultDto
    {
        public int TotalProducts { get; set; }

        /// <summary>El comercio más barato que tiene el 100 % de la lista (null si ninguno la tiene completa).</summary>
        public Guid? BestCompleteRetailId { get; set; }

        /// <summary>El comercio con el total más bajo, sin importar cuántos productos tenga.</summary>
        public Guid? CheapestRetailId { get; set; }

        /// <summary>El que más productos de la lista tiene (desempata el más barato).</summary>
        public Guid? BestCoverageRetailId { get; set; }

        /// <summary>Avisos para mostrar al usuario, ej. "el más barato no tiene 3 productos".</summary>
        public List<string> Warnings { get; set; } = new();

        /// <summary>Productos que no tiene ningún comercio.</summary>
        public List<ComparisonMissingDto> MissingEverywhere { get; set; } = new();

        /// <summary>Comercios ordenados por cobertura (desc) y total (asc).</summary>
        public List<RetailComparisonDto> Retails { get; set; } = new();
    }

    public class RetailComparisonDto
    {
        public Guid RetailId { get; set; }
        public string RetailName { get; set; } = string.Empty;
        public string? Chain { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public string? Address { get; set; }

        public int FoundProducts { get; set; }
        public int TotalProducts { get; set; }

        /// <summary>Porcentaje de productos de la lista que tiene (0 a 100).</summary>
        public decimal CoveragePercent { get; set; }
        public bool IsComplete { get; set; }

        /// <summary>Suma de precio × cantidad de los productos que tiene.</summary>
        public decimal Total { get; set; }

        public List<ComparisonItemDto> Items { get; set; } = new();
        public List<ComparisonMissingDto> Missing { get; set; } = new();
    }

    public class ComparisonItemDto
    {
        public Guid ProductId { get; set; }
        public Guid PriceId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? Brand { get; set; }
        public decimal Amount { get; set; }
        public decimal UnitPrice { get; set; }
        public string Presentation { get; set; } = string.Empty;
        public decimal Subtotal { get; set; }
        public DateTime PriceDate { get; set; }
    }

    public class ComparisonMissingDto
    {
        public Guid ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
    }
}
