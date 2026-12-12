using System.Text.RegularExpressions;

namespace ChanguitoApp.Application.Import
{
    /// <summary>
    /// Clasifica productos automáticamente en categorías oficiales usando reglas de palabras clave
    /// y marcas configuradas en appsettings.json. Evalúa las reglas en orden (primera coincidencia gana).
    /// </summary>
    public sealed partial class ProductCategoryClassifier
    {
        private readonly List<CompiledRule> _rules;

        public ProductCategoryClassifier(IEnumerable<CategoryRuleOption>? rules)
        {
            _rules = new List<CompiledRule>();

            if (rules is null)
            {
                return;
            }

            foreach (var rule in rules)
            {
                var categoryName = TextNormalizer.Clean(rule.CategoryName);
                if (categoryName is null)
                {
                    continue;
                }

                var keywordPatterns = new List<string>();
                foreach (var rawKeyword in rule.Keywords ?? Enumerable.Empty<string>())
                {
                    var trimmed = rawKeyword?.Trim();
                    if (string.IsNullOrWhiteSpace(trimmed))
                    {
                        continue;
                    }

                    var isPrefix = trimmed.EndsWith('*');
                    var core = isPrefix ? trimmed[..^1] : trimmed;
                    var normalized = NormalizeForTokens(core);
                    if (string.IsNullOrEmpty(normalized))
                    {
                        continue;
                    }

                    var escaped = Regex.Escape(normalized);
                    keywordPatterns.Add(isPrefix ? $@"\b{escaped}" : $@"\b{escaped}\b");
                }

                var brands = (rule.Brands ?? Enumerable.Empty<string>())
                    .Select(NormalizeForTokens)
                    .Where(b => !string.IsNullOrEmpty(b))
                    .ToHashSet(StringComparer.Ordinal);

                if (keywordPatterns.Count == 0 && brands.Count == 0)
                {
                    continue;
                }

                Regex? keywordRegex = keywordPatterns.Count > 0
                    ? new Regex(
                        string.Join("|", keywordPatterns),
                        RegexOptions.Compiled | RegexOptions.CultureInvariant)
                    : null;

                _rules.Add(new CompiledRule(categoryName, keywordRegex, brands));
            }
        }

        public bool HasRules => _rules.Count > 0;

        /// <summary>
        /// Devuelve el nombre de la categoría sugerida para el producto, o null si ninguna regla coincide.
        /// Prioriza coincidencia por palabra clave en el nombre y, como respaldo, por marca exacta.
        /// </summary>
        public string? Classify(string? productName, string? brand)
        {
            if (_rules.Count == 0)
            {
                return null;
            }

            var normalizedName = NormalizeForTokens(productName);
            var normalizedBrand = NormalizeForTokens(brand);

            // 1. Primera pasada: palabras clave sobre el nombre (evita que marcas multipropósito como Arcor o Marolio
            //    clasifiquen mal un producto cuyo nombre indica claramente otra categoría).
            if (!string.IsNullOrEmpty(normalizedName))
            {
                foreach (var rule in _rules)
                {
                    if (rule.KeywordRegex is not null && rule.KeywordRegex.IsMatch(normalizedName))
                    {
                        return rule.CategoryName;
                    }
                }
            }

            // 2. Segunda pasada: marca exacta cuando el nombre no alcanzó para decidir.
            if (!string.IsNullOrEmpty(normalizedBrand))
            {
                foreach (var rule in _rules)
                {
                    if (rule.Brands.Contains(normalizedBrand))
                    {
                        return rule.CategoryName;
                    }
                }
            }

            return null;
        }

        private static string NormalizeForTokens(string? value)
        {
            var comparison = TextNormalizer.ForComparison(value);
            if (string.IsNullOrEmpty(comparison))
            {
                return string.Empty;
            }

            return NonAlphanumeric().Replace(comparison, " ").Trim();
        }

        [GeneratedRegex(@"[^a-z0-9]+")]
        private static partial Regex NonAlphanumeric();

        private sealed record CompiledRule(
            string CategoryName,
            Regex? KeywordRegex,
            HashSet<string> Brands);
    }
}
