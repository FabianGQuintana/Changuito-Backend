namespace ChanguitoApp.Application.Import
{
    /// <summary>Sección "Import" de appsettings.json.</summary>
    public class ImportOptions
    {
        public const string SectionName = "Import";

        /// <summary>Categoría a la que van los productos nuevos cuando ninguna regla coincide.</summary>
        public string UncategorizedCategoryName { get; set; } = "Sin categorizar";

        /// <summary>Si una corrida trae menos de este porcentaje de filas que la última exitosa, se marca como sospechosa.</summary>
        public int MinRowsPercentOfPrevious { get; set; } = 10;

        public ImportScheduleOptions Schedule { get; set; } = new();

        /// <summary>
        /// Reglas ordenadas de autocategorización por palabras clave y marcas para cargas automáticas (SEPA)
        /// y para el endpoint Admin de re-clasificación masiva.
        /// </summary>
        public List<CategoryRuleOption> CategoryRules { get; set; } = new();

        /// <summary>Respaldo cuando ninguna regla coincide: usar la categoría dominante de la marca.</summary>
        public BrandInferenceOptions BrandInference { get; set; } = new();

        /// <summary>Último respaldo: palabras del nombre que casi siempre aparecen en una misma categoría.</summary>
        public WordInferenceOptions WordInference { get; set; } = new();

        /// <summary>Al terminar una importación, categorizar lo que quedó en "Sin categorizar" (marca y palabras).</summary>
        public bool AutoCategorizeAfterImport { get; set; } = true;
    }

    public class WordInferenceOptions
    {
        public bool Enabled { get; set; } = true;

        /// <summary>Productos categorizados en los que debe aparecer la palabra para tenerla en cuenta.</summary>
        public int MinOccurrences { get; set; } = 8;

        /// <summary>Proporción mínima (0 a 1) de esos productos que deben estar en la misma categoría.</summary>
        public double MinShare { get; set; } = 0.9;

        public int MinWordLength { get; set; } = 3;

        /// <summary>Palabras que no dicen nada de la categoría: envases, unidades, colores, tamaños, cadenas.</summary>
        public List<string> StopWords { get; set; } = new()
        {
            "con", "sin", "para", "por", "del", "los", "las", "uni", "unid", "unidad", "unidades",
            "grs", "gramos", "kgs", "lts", "litro", "litros", "cms", "mts",
            "paq", "cja", "bot", "bsa", "pot", "doy", "est", "pch", "sob", "lat", "brk", "fco", "bja", "tab", "pet", "aer", "bde",
            "surt", "surtido", "varios", "color", "colores", "negro", "negra", "blanco", "blanca", "gris", "azul", "rojo", "roja",
            "verde", "rosa", "amarillo", "bco", "neg", "grande", "chico", "chica", "mediano", "mediana", "mini", "maxi",
            "pack", "set", "kit", "classic", "clasico", "clasica", "original", "nuevo", "nueva", "extra", "premium", "light",
            "carrefour", "dia", "check", "anonima", "home", "essential", "soft", "cristal", "mercado"
        };
    }

    public class BrandInferenceOptions
    {
        public bool Enabled { get; set; } = true;

        /// <summary>Productos categorizados que necesita la marca para poder sugerir.</summary>
        public int MinProducts { get; set; } = 4;

        /// <summary>Proporción mínima (0 a 1) de la categoría mayoritaria dentro de la marca.</summary>
        public double MinShare { get; set; } = 0.8;

        /// <summary>Marcas genéricas o propias de cadenas que venden de todo: nunca se usan para inferir.</summary>
        public List<string> IgnoredBrands { get; set; } = new()
        {
            "Sin marca", "S/D", "Generico", "Genérico", "No Aplica Marca", "Varios",
            "Carrefour", "Carrefour Classic", "Dia", "Check", "La Anonima", "Coto", "Changomas", "Vea", "Disco", "Jumbo"
        };
    }

    public class CategoryRuleOption
    {
        /// <summary>Nombre exacto de la categoría destino (ej. "Lácteos").</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>
        /// Palabras o frases clave buscadas sobre el nombre del producto (sin tildes ni mayúsculas).
        /// Por defecto coincide por palabra completa; si termina en '*' coincide por prefijo (ej. "galletit*").
        /// </summary>
        public List<string> Keywords { get; set; } = new();

        /// <summary>Marcas exactas asociadas a la categoría (sin tildes ni mayúsculas).</summary>
        public List<string> Brands { get; set; } = new();
    }

    public class ImportScheduleOptions
    {
        /// <summary>Si es false, el worker no corre solo (se puede seguir pidiendo a mano).</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Hora UTC de la corrida diaria. 07:00 UTC = 04:00 en Argentina.</summary>
        public string DailyAtUtc { get; set; } = "07:00";

        /// <summary>Fuentes que corre el worker programado.</summary>
        public List<string> Sources { get; set; } = new() { "SEPA" };
    }
}
