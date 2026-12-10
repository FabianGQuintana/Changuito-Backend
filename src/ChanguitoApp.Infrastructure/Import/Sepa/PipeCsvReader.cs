namespace ChanguitoApp.Infrastructure.Import.Sepa
{
    /// <summary>
    /// Lector mínimo de los CSV de SEPA: separados por '|', con encabezado, línea a línea.
    /// Las filas que no tienen la misma cantidad de columnas que el encabezado
    /// (por ejemplo la leyenda "Última actualización" del final) se cuentan como inválidas.
    /// </summary>
    public sealed class PipeCsvReader
    {
        private readonly TextReader _reader;
        private readonly Dictionary<string, int> _columns;
        private string[] _current = Array.Empty<string>();

        public int BadRows { get; private set; }

        private PipeCsvReader(TextReader reader, Dictionary<string, int> columns)
        {
            _reader = reader;
            _columns = columns;
        }

        public static PipeCsvReader? Open(TextReader reader)
        {
            string? header;
            do
            {
                header = reader.ReadLine();
                if (header is null) return null;
            } while (string.IsNullOrWhiteSpace(header));

            var names = Split(header.TrimStart('\uFEFF'));
            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < names.Length; i++)
                columns.TryAdd(names[i].Trim(), i);

            return new PipeCsvReader(reader, columns);
        }

        public bool HasColumn(string name) => _columns.ContainsKey(name);

        public IReadOnlyCollection<string> Columns => _columns.Keys;

        /// <summary>Avanza a la próxima fila válida. Devuelve false al final del archivo.</summary>
        public bool Read()
        {
            string? line;
            while ((line = _reader.ReadLine()) is not null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var fields = Split(line);
                if (fields.Length != _columns.Count)
                {
                    BadRows++;
                    continue;
                }

                _current = fields;
                return true;
            }
            return false;
        }

        /// <summary>Valor de la columna en la fila actual, o null si no existe o está vacía.</summary>
        public string? Get(string column)
        {
            if (!_columns.TryGetValue(column, out var index) || index >= _current.Length) return null;
            var value = _current[index].Trim();
            return value.Length == 0 ? null : value;
        }

        private static string[] Split(string line)
        {
            var parts = line.Split('|');
            for (var i = 0; i < parts.Length; i++)
            {
                var p = parts[i].Trim();
                if (p.Length >= 2 && p[0] == '"' && p[^1] == '"')
                    p = p[1..^1].Replace("\"\"", "\"");
                parts[i] = p;
            }
            return parts;
        }
    }
}
