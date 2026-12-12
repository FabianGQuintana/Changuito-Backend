namespace ChanguitoApp.Application.Import
{
    /// <summary>
    /// Aprende de los productos ya categorizados qué categoría domina en cada marca y la sugiere
    /// para los productos de esa marca que las reglas no pudieron clasificar.
    /// Solo sugiere cuando la marca tiene suficientes productos y una categoría claramente mayoritaria.
    /// </summary>
    public sealed class BrandCategoryIndex
    {
        // marca normalizada -> (categoría normalizada -> (nombre para mostrar, cantidad))
        private readonly Dictionary<string, Dictionary<string, (string Name, int Count)>> _counts = new(StringComparer.Ordinal);
        private readonly HashSet<string> _ignoredBrands;
        private readonly BrandInferenceOptions _options;

        public BrandCategoryIndex(BrandInferenceOptions? options)
        {
            _options = options ?? new BrandInferenceOptions();
            _ignoredBrands = _options.IgnoredBrands
                .Select(TextNormalizer.ForComparison)
                .Where(b => b.Length > 0)
                .ToHashSet(StringComparer.Ordinal);
        }

        public bool Enabled => _options.Enabled;

        /// <summary>Suma <paramref name="count"/> productos de la marca a la categoría indicada.</summary>
        public void Add(string? brand, string? categoryName, int count = 1)
        {
            if (!_options.Enabled || count <= 0)
            {
                return;
            }

            var brandKey = TextNormalizer.ForComparison(brand);
            var categoryKey = TextNormalizer.ForComparison(categoryName);
            if (brandKey.Length == 0 || categoryKey.Length == 0 || _ignoredBrands.Contains(brandKey))
            {
                return;
            }

            if (!_counts.TryGetValue(brandKey, out var byCategory))
            {
                byCategory = new Dictionary<string, (string, int)>(StringComparer.Ordinal);
                _counts[brandKey] = byCategory;
            }

            byCategory[categoryKey] = byCategory.TryGetValue(categoryKey, out var current)
                ? (current.Name, current.Count + count)
                : (categoryName!.Trim(), count);
        }

        /// <summary>
        /// Devuelve la categoría dominante de la marca, o null si la marca tiene pocos productos
        /// categorizados o ninguna categoría alcanza la proporción mínima.
        /// </summary>
        public string? Suggest(string? brand)
        {
            if (!_options.Enabled)
            {
                return null;
            }

            var brandKey = TextNormalizer.ForComparison(brand);
            if (brandKey.Length == 0 || !_counts.TryGetValue(brandKey, out var byCategory))
            {
                return null;
            }

            var total = 0;
            (string Name, int Count) best = default;
            foreach (var entry in byCategory.Values)
            {
                total += entry.Count;
                if (entry.Count > best.Count)
                {
                    best = entry;
                }
            }

            if (total < _options.MinProducts || best.Count < total * _options.MinShare)
            {
                return null;
            }

            return best.Name;
        }
    }
}
