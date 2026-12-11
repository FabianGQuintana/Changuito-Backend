namespace ChanguitoApp.Application.Import
{
    public enum MatchKind
    {
        None = 0,
        KnownRetailProduct = 1,
        Ean = 2,
        Text = 3
    }

    public record MatchResult(Guid? ProductId, MatchKind Kind)
    {
        public static readonly MatchResult NoMatch = new(null, MatchKind.None);
    }

    /// <summary>
    /// Asocia una fila de una fuente externa a un Product existente (guía, sección 4.2):
    /// 1) RetailProduct ya asociado, 2) EAN, 3) nombre + marca + unidad normalizados.
    /// Sin fuzzy matching: un falso positivo arruina la comparación.
    /// Trabaja en memoria; el ImportService carga los índices una vez por corrida.
    /// </summary>
    public class ProductMatcher
    {
        private readonly Dictionary<string, Guid> _byEan;
        private readonly Dictionary<string, Guid> _byText;

        public ProductMatcher(
            IDictionary<string, Guid> eanIndex,
            IEnumerable<ProductMatchCandidate> candidatesWithoutEan)
        {
            _byEan = new Dictionary<string, Guid>(eanIndex, StringComparer.Ordinal);
            _byText = new Dictionary<string, Guid>(StringComparer.Ordinal);

            foreach (var c in candidatesWithoutEan)
                _byText.TryAdd(TextKey(c.Name, c.Brand, c.UnitOfMeasurement), c.Id);
        }

        public MatchResult Match(Guid? knownProductId, string? ean, string name, string? brand, string unit)
        {
            if (knownProductId.HasValue)
                return new MatchResult(knownProductId, MatchKind.KnownRetailProduct);

            if (ean is not null && _byEan.TryGetValue(ean, out var byEan))
                return new MatchResult(byEan, MatchKind.Ean);

            // Por texto solo si la fila no trae EAN: con EAN distinto son productos distintos
            if (ean is null && _byText.TryGetValue(TextKey(name, brand, unit), out var byText))
                return new MatchResult(byText, MatchKind.Text);

            return MatchResult.NoMatch;
        }

        /// <summary>Registra un Product recién creado para que las filas siguientes lo encuentren.</summary>
        public void Register(Guid productId, string? ean, string name, string? brand, string unit)
        {
            if (ean is not null)
                _byEan[ean] = productId;
            else
                _byText.TryAdd(TextKey(name, brand, unit), productId);
        }

        public static string TextKey(string name, string? brand, string unit)
            => $"{TextNormalizer.ForComparison(name)}|{TextNormalizer.ForComparison(brand)}|{TextNormalizer.ForComparison(unit)}";
    }
}
