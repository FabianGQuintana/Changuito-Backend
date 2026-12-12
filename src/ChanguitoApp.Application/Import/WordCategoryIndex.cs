using System.Text.RegularExpressions;

namespace ChanguitoApp.Application.Import
{
    /// <summary>
    /// Aprende de los nombres de los productos ya categorizados qué palabras aparecen casi siempre en una
    /// misma categoría (por ejemplo "panty", "listerine", "crackers") y las usa para sugerir la categoría
    /// de productos cuyo nombre no coincidió con ninguna regla.
    /// </summary>
    public sealed partial class WordCategoryIndex
    {
        // palabra -> (categoría normalizada -> (nombre para mostrar, cantidad))
        private readonly Dictionary<string, Dictionary<string, (string Name, int Count)>> _counts = new(StringComparer.Ordinal);
        private readonly HashSet<string> _stopWords;
        private readonly WordInferenceOptions _options;

        public WordCategoryIndex(WordInferenceOptions? options)
        {
            _options = options ?? new WordInferenceOptions();
            _stopWords = _options.StopWords
                .Select(TextNormalizer.ForComparison)
                .Where(w => w.Length > 0)
                .ToHashSet(StringComparer.Ordinal);
        }

        public bool Enabled => _options.Enabled;

        /// <summary>Registra el nombre de un producto que pertenece a la categoría indicada.</summary>
        public void Add(string? productName, string? categoryName)
        {
            if (!_options.Enabled)
            {
                return;
            }

            var categoryKey = TextNormalizer.ForComparison(categoryName);
            if (categoryKey.Length == 0)
            {
                return;
            }

            foreach (var word in Words(productName))
            {
                if (!_counts.TryGetValue(word, out var byCategory))
                {
                    byCategory = new Dictionary<string, (string, int)>(StringComparer.Ordinal);
                    _counts[word] = byCategory;
                }

                byCategory[categoryKey] = byCategory.TryGetValue(categoryKey, out var current)
                    ? (current.Name, current.Count + 1)
                    : (categoryName!.Trim(), 1);
            }
        }

        /// <summary>
        /// Cada palabra del nombre que sea "fuerte" (aparece en suficientes productos y casi siempre en la
        /// misma categoría) vota por su categoría. Gana la más votada; si hay empate no se sugiere nada.
        /// </summary>
        public string? Suggest(string? productName)
        {
            if (!_options.Enabled)
            {
                return null;
            }

            var votes = new Dictionary<string, (string Name, int Votes)>(StringComparer.Ordinal);
            foreach (var word in Words(productName))
            {
                if (StrongCategory(word) is not { } strong)
                {
                    continue;
                }

                votes[strong.Key] = votes.TryGetValue(strong.Key, out var current)
                    ? (current.Name, current.Votes + 1)
                    : (strong.Name, 1);
            }

            if (votes.Count == 0)
            {
                return null;
            }

            var ranked = votes.Values.OrderByDescending(v => v.Votes).ToList();
            return ranked.Count > 1 && ranked[0].Votes == ranked[1].Votes ? null : ranked[0].Name;
        }

        private (string Key, string Name)? StrongCategory(string word)
        {
            if (!_counts.TryGetValue(word, out var byCategory))
            {
                return null;
            }

            var total = 0;
            var best = (Key: string.Empty, Name: string.Empty, Count: 0);
            foreach (var (key, entry) in byCategory)
            {
                total += entry.Count;
                if (entry.Count > best.Count)
                {
                    best = (key, entry.Name, entry.Count);
                }
            }

            return total >= _options.MinOccurrences && best.Count >= total * _options.MinShare
                ? (best.Key, best.Name)
                : null;
        }

        private IEnumerable<string> Words(string? productName)
        {
            var normalized = OnlyLetters().Replace(TextNormalizer.ForComparison(productName), " ");
            return normalized
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length >= _options.MinWordLength && !_stopWords.Contains(w))
                .Distinct(StringComparer.Ordinal);
        }

        // Los números y medidas ("500", "x6", "3530w") no dicen nada de la categoría
        [GeneratedRegex("[^a-z ]+")]
        private static partial Regex OnlyLetters();
    }
}
