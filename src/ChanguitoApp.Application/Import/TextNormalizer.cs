using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ChanguitoApp.Application.Import
{
    /// <summary>
    /// Limpieza de textos que llegan de las fuentes externas.
    /// </summary>
    public static partial class TextNormalizer
    {
        private static readonly CultureInfo Spanish = new("es-AR");

        [GeneratedRegex(@"\s+")]
        private static partial Regex Spaces();

        /// <summary>Trim y colapsa espacios. Devuelve null si queda vacío.</summary>
        public static string? Clean(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return Spaces().Replace(value.Trim(), " ");
        }

        /// <summary>Texto para mostrar: limpio y en Title Case ("YERBA MATE" → "Yerba Mate").</summary>
        public static string ForDisplay(string? value, int maxLength)
        {
            var clean = Clean(value) ?? string.Empty;
            var titled = Spanish.TextInfo.ToTitleCase(clean.ToLower(Spanish));
            return titled.Length <= maxLength ? titled : titled[..maxLength].TrimEnd();
        }

        /// <summary>Clave para comparar: minúsculas, sin tildes y con espacios colapsados.</summary>
        public static string ForComparison(string? value)
        {
            var clean = Clean(value);
            if (clean is null) return string.Empty;

            var decomposed = clean.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            foreach (var c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        /// <summary>Recorta a la longitud máxima de la columna.</summary>
        public static string Truncate(string value, int maxLength)
            => value.Length <= maxLength ? value : value[..maxLength].TrimEnd();
    }
}
