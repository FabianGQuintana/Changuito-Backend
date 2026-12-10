namespace ChanguitoApp.Application.Import
{
    /// <summary>
    /// Limpieza y validación de códigos de barras (EAN-8, UPC-A, EAN-13, GTIN-14).
    /// </summary>
    public static class EanHelper
    {
        /// <summary>
        /// Devuelve el EAN normalizado (8 o 13 dígitos) o null si no es un código válido.
        /// Quita espacios y guiones, completa UPC-A (12) a 13 con un cero, recorta ceros
        /// de más a la izquierda y valida el dígito verificador.
        /// </summary>
        public static string? Normalize(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;

            var digits = new string(raw.Where(c => !char.IsWhiteSpace(c) && c != '-').ToArray());
            if (digits.Length == 0 || !digits.All(char.IsAsciiDigit)) return null;

            // GTIN-14 o códigos rellenados con ceros: recortar a 13
            while (digits.Length > 13 && digits[0] == '0')
                digits = digits[1..];

            if (digits.Length == 12)
                digits = "0" + digits;

            if (digits.Length != 8 && digits.Length != 13) return null;
            if (digits.All(c => c == '0')) return null;

            return HasValidCheckDigit(digits) ? digits : null;
        }

        /// <summary>Valida el dígito verificador GS1 (módulo 10, pesos 3 y 1 desde la derecha).</summary>
        public static bool HasValidCheckDigit(string digits)
        {
            if (string.IsNullOrEmpty(digits) || !digits.All(char.IsAsciiDigit) || digits.Length < 2)
                return false;

            var sum = 0;
            // Recorre de derecha a izquierda sin contar el verificador
            for (int i = digits.Length - 2, pos = 0; i >= 0; i--, pos++)
            {
                var d = digits[i] - '0';
                sum += pos % 2 == 0 ? d * 3 : d;
            }

            var check = (10 - sum % 10) % 10;
            return check == digits[^1] - '0';
        }
    }
}
