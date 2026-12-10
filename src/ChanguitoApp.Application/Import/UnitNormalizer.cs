using System.Globalization;
using System.Text.RegularExpressions;

namespace ChanguitoApp.Application.Import
{
    /// <summary>Presentación de un producto llevada a las unidades de Changuito.</summary>
    /// <param name="Unit">Unidad de Product.UnitOfMeasurement: "kg", "l", "unidad" (o la original si no se reconoce).</param>
    /// <param name="Quantity">Cantidad en esa unidad. Ej.: 500 g → 0,5 (kg).</param>
    public record NormalizedPresentation(string Unit, decimal Quantity)
    {
        /// <summary>Texto que se guarda en Price.Quantity (punto decimal, sin ceros de más).</summary>
        public string QuantityText => Quantity.ToString("0.####", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Convierte las unidades de las fuentes (gr, GRM, cc, lt, un...) a kg, l o unidad.
    /// </summary>
    public static partial class UnitNormalizer
    {
        public const string Kilogram = "kg";
        public const string Liter = "l";
        public const string Unit = "unidad";

        // unidad de origen → (unidad destino, factor)
        private static readonly Dictionary<string, (string Unit, decimal Factor)> Equivalences =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["g"] = (Kilogram, 0.001m),
                ["gr"] = (Kilogram, 0.001m),
                ["grs"] = (Kilogram, 0.001m),
                ["grm"] = (Kilogram, 0.001m),
                ["gramo"] = (Kilogram, 0.001m),
                ["gramos"] = (Kilogram, 0.001m),
                ["kg"] = (Kilogram, 1m),
                ["kgs"] = (Kilogram, 1m),
                ["kilo"] = (Kilogram, 1m),
                ["kilos"] = (Kilogram, 1m),
                ["ml"] = (Liter, 0.001m),
                ["cc"] = (Liter, 0.001m),
                ["cm3"] = (Liter, 0.001m),
                ["l"] = (Liter, 1m),
                ["lt"] = (Liter, 1m),
                ["lts"] = (Liter, 1m),
                ["ltr"] = (Liter, 1m),
                ["litro"] = (Liter, 1m),
                ["litros"] = (Liter, 1m),
                ["un"] = (Unit, 1m),
                ["u"] = (Unit, 1m),
                ["uni"] = (Unit, 1m),
                ["und"] = (Unit, 1m),
                ["unid"] = (Unit, 1m),
                ["unidad"] = (Unit, 1m),
                ["unidades"] = (Unit, 1m),
            };

        // "Yerba Playadito 500 g", "Gaseosa 2,25 Lt", "Leche 1L"
        [GeneratedRegex(@"(?<qty>\d+(?:[.,]\d+)?)\s*(?<unit>kgs?|kilos?|grs?|grm|gramos?|g|ml|cc|cm3|lts?|ltr|litros?|l|un|unid|unidades?)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex QuantityInName();

        /// <summary>
        /// Normaliza la presentación. Si la fuente no trae cantidad/unidad, intenta sacarla del nombre.
        /// Si no hay forma de saberla, devuelve 1 unidad.
        /// </summary>
        public static NormalizedPresentation Normalize(decimal? quantity, string? unit, string? name = null)
        {
            var cleanUnit = unit?.Trim().TrimEnd('.');

            if (quantity is > 0 && !string.IsNullOrWhiteSpace(cleanUnit))
                return Convert(quantity.Value, cleanUnit);

            if (!string.IsNullOrWhiteSpace(name))
            {
                var match = QuantityInName().Match(name);
                if (match.Success && TryParseDecimal(match.Groups["qty"].Value, out var fromName) && fromName > 0)
                    return Convert(fromName, match.Groups["unit"].Value);
            }

            if (quantity is > 0)
                return new NormalizedPresentation(Unit, quantity.Value);

            return new NormalizedPresentation(Unit, 1m);
        }

        /// <summary>Lee un decimal con punto o coma decimal ("1.5", "1,5").</summary>
        public static bool TryParseDecimal(string? text, out decimal value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            var t = text.Trim().Replace("$", "").Trim();
            // Si solo tiene coma, es separador decimal
            if (t.Contains(',') && !t.Contains('.')) t = t.Replace(',', '.');
            return decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
        }

        private static NormalizedPresentation Convert(decimal quantity, string unit)
        {
            if (Equivalences.TryGetValue(unit, out var eq))
                return new NormalizedPresentation(eq.Unit, decimal.Round(quantity * eq.Factor, 4));

            // Unidad desconocida (mt, m2, pack...): se conserva tal cual
            return new NormalizedPresentation(unit.ToLowerInvariant(), quantity);
        }
    }
}
