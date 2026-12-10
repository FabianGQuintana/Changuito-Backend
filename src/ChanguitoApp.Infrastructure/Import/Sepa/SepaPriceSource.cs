using System.Globalization;
using System.IO.Compression;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using ChanguitoApp.Application.DTOs.Import;
using ChanguitoApp.Application.Import;
using ChanguitoApp.Application.Interfaces.Import;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ChanguitoApp.Infrastructure.Import.Sepa
{
    /// <summary>
    /// Fuente SEPA (Precios Claros). Lee el zip diario en streaming: un zip por comercio,
    /// cada uno con comercio.csv, sucursales.csv y productos.csv separados por '|'.
    /// Solo emite las sucursales de las provincias configuradas (Corrientes = AR-W);
    /// los comercios sin sucursales ahí se saltean sin leer sus productos.
    /// </summary>
    public class SepaPriceSource : IPriceSource
    {
        public const string SourceName = "SEPA";

        private static readonly (DayOfWeek Day, string Column)[] DayColumns =
        {
            (DayOfWeek.Monday, "sucursales_lunes_horario_atencion"),
            (DayOfWeek.Tuesday, "sucursales_martes_horario_atencion"),
            (DayOfWeek.Wednesday, "sucursales_miercoles_horario_atencion"),
            (DayOfWeek.Thursday, "sucursales_jueves_horario_atencion"),
            (DayOfWeek.Friday, "sucursales_viernes_horario_atencion"),
            (DayOfWeek.Saturday, "sucursales_sabado_horario_atencion"),
            (DayOfWeek.Sunday, "sucursales_domingo_horario_atencion"),
        };

        private readonly HttpClient _http;
        private readonly SepaOptions _options;
        private readonly ILogger<SepaPriceSource> _logger;
        private readonly HashSet<string> _provinces;
        private readonly HashSet<string> _localities;

        public SepaPriceSource(HttpClient http, IOptions<SepaOptions> options, ILogger<SepaPriceSource> logger)
        {
            _http = http;
            _options = options.Value;
            _logger = logger;
            _provinces = _options.Provinces.Select(TextNormalizer.ForComparison).ToHashSet();
            _localities = _options.Localities.Select(TextNormalizer.ForComparison).ToHashSet();
        }

        public string Name => SourceName;

        public async Task<string?> GetVersionAsync(CancellationToken ct)
        {
            if (!_options.Enabled) return null;

            if (!string.IsNullOrWhiteSpace(_options.LocalZipPath))
            {
                var file = new FileInfo(_options.LocalZipPath);
                return file.Exists
                    ? $"file:{file.Name}:{file.Length}:{file.LastWriteTimeUtc:O}"
                    : null;
            }

            var resource = await ResolveLatestResourceAsync(ct);
            return $"{resource.Url}|{(resource.LastModified ?? resource.Created)?.ToString("O")}";
        }

        public async IAsyncEnumerable<SourceBranchDto> ReadAsync([EnumeratorCancellation] CancellationToken ct)
        {
            if (!_options.Enabled)
            {
                _logger.LogWarning("La fuente SEPA está deshabilitada (Import:Sepa:Enabled = false).");
                yield break;
            }

            string zipPath;
            var deleteAfter = false;

            if (!string.IsNullOrWhiteSpace(_options.LocalZipPath))
            {
                zipPath = _options.LocalZipPath;
                if (!File.Exists(zipPath))
                    throw new FileNotFoundException($"No existe el zip de SEPA configurado en Import:Sepa:LocalZipPath: {zipPath}");
            }
            else
            {
                zipPath = await DownloadLatestAsync(ct);
                deleteAfter = true;
            }

            try
            {
                await foreach (var branch in ReadZipAsync(zipPath, ct))
                    yield return branch;
            }
            finally
            {
                if (deleteAfter) TryDelete(zipPath);
            }
        }

        /// <summary>Lee un zip de SEPA ya descargado. Público para poder probarlo con un zip de muestra.</summary>
        public async IAsyncEnumerable<SourceBranchDto> ReadZipAsync(
            string zipPath,
            [EnumeratorCancellation] CancellationToken ct)
        {
            using var outer = ZipFile.OpenRead(zipPath);

            // Formato habitual: un zip por comercio dentro del zip del día
            foreach (var entry in outer.Entries.Where(e => e.FullName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)))
            {
                ct.ThrowIfCancellationRequested();

                var innerPath = Path.Combine(Path.GetTempPath(), $"sepa-{Guid.NewGuid():N}.zip");
                try
                {
                    entry.ExtractToFile(innerPath);
                    using var inner = ZipFile.OpenRead(innerPath);

                    foreach (var group in GroupCsvByFolder(inner))
                        await foreach (var branch in ReadGroupAsync(entry.FullName, group, ct))
                            yield return branch;
                }
                finally
                {
                    TryDelete(innerPath);
                }
            }

            // Por si algún día viene "plano" (carpetas con los CSV directamente en el zip del día)
            foreach (var group in GroupCsvByFolder(outer))
                await foreach (var branch in ReadGroupAsync(group.Key, group, ct))
                    yield return branch;
        }

        private static IEnumerable<IGrouping<string, ZipArchiveEntry>> GroupCsvByFolder(ZipArchive archive)
            => archive.Entries
                .Where(e => e.FullName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                .GroupBy(e => Path.GetDirectoryName(e.FullName) ?? string.Empty);

        private async IAsyncEnumerable<SourceBranchDto> ReadGroupAsync(
            string label,
            IEnumerable<ZipArchiveEntry> entries,
            [EnumeratorCancellation] CancellationToken ct)
        {
            var files = entries.ToDictionary(e => e.Name.ToLowerInvariant(), e => e);
            if (!files.TryGetValue("sucursales.csv", out var sucursalesEntry)
                || !files.TryGetValue("productos.csv", out var productosEntry))
            {
                yield break;
            }

            var chains = files.TryGetValue("comercio.csv", out var comercioEntry)
                ? ReadChains(comercioEntry)
                : new Dictionary<string, (string Name, string? Url)>();

            var branches = ReadBranches(sucursalesEntry, chains, out var badBranchRows);
            if (branches.Count == 0)
                yield break; // La mayoría de los comercios: ninguna sucursal en la provincia

            _logger.LogInformation("SEPA {Label}: {Count} sucursales en la zona configurada", label, branches.Count);

            var rowsByBranch = branches.Keys.ToDictionary(k => k, _ => new List<SourceRowDto>());
            var badRows = badBranchRows;

            await using (var stream = productosEntry.Open())
            using (var text = new StreamReader(stream, detectEncodingFromByteOrderMarks: true))
            {
                var csv = PipeCsvReader.Open(text);
                if (csv is null) yield break;

                var count = 0;
                while (csv.Read())
                {
                    if (++count % 50_000 == 0) ct.ThrowIfCancellationRequested();

                    var key = BranchKey(csv.Get("id_comercio"), csv.Get("id_bandera"), csv.Get("id_sucursal"));
                    if (key is null || !rowsByBranch.TryGetValue(key, out var list)) continue;

                    var row = ParseRow(csv);
                    if (row is null) { badRows++; continue; }
                    list.Add(row);
                }
                badRows += csv.BadRows;
            }

            var first = true;
            foreach (var (key, retail) in branches)
            {
                yield return new SourceBranchDto(retail, rowsByBranch[key], first ? badRows : 0);
                first = false;
            }
        }

        private static Dictionary<string, (string Name, string? Url)> ReadChains(ZipArchiveEntry entry)
        {
            var result = new Dictionary<string, (string, string?)>();
            using var text = new StreamReader(entry.Open(), detectEncodingFromByteOrderMarks: true);
            var csv = PipeCsvReader.Open(text);
            if (csv is null) return result;

            while (csv.Read())
            {
                var key = $"{csv.Get("id_comercio")}-{csv.Get("id_bandera")}";
                var name = csv.Get("comercio_bandera_nombre") ?? csv.Get("comercio_razon_social") ?? key;
                result.TryAdd(key, (name, NormalizeUrl(csv.Get("comercio_bandera_url"))));
            }
            return result;
        }

        private Dictionary<string, SourceRetailDto> ReadBranches(
            ZipArchiveEntry entry,
            Dictionary<string, (string Name, string? Url)> chains,
            out int badRows)
        {
            var result = new Dictionary<string, SourceRetailDto>();
            using var text = new StreamReader(entry.Open(), detectEncodingFromByteOrderMarks: true);
            var csv = PipeCsvReader.Open(text);
            badRows = 0;
            if (csv is null) return result;

            while (csv.Read())
            {
                var province = csv.Get("sucursales_provincia");
                if (!_provinces.Contains(TextNormalizer.ForComparison(province))) continue;

                var locality = csv.Get("sucursales_localidad");
                if (_localities.Count > 0 && !_localities.Contains(TextNormalizer.ForComparison(locality))) continue;

                var idComercio = csv.Get("id_comercio");
                var idBandera = csv.Get("id_bandera");
                var key = BranchKey(idComercio, idBandera, csv.Get("id_sucursal"));
                if (key is null) { badRows++; continue; }

                chains.TryGetValue($"{idComercio}-{idBandera}", out var chain);

                var hours = new Dictionary<DayOfWeek, string>();
                foreach (var (day, column) in DayColumns)
                {
                    var value = csv.Get(column);
                    if (value is not null) hours[day] = value;
                }

                result.TryAdd(key, new SourceRetailDto(
                    ExternalId: $"{SourceName}:{key}",
                    Chain: chain.Name ?? $"Comercio {idComercio}",
                    Name: csv.Get("sucursales_nombre") ?? key,
                    Url: chain.Url,
                    Street: csv.Get("sucursales_calle"),
                    Number: csv.Get("sucursales_numero"),
                    Latitude: ParseCoordinate(csv.Get("sucursales_latitud")),
                    Longitude: ParseCoordinate(csv.Get("sucursales_longitud")),
                    Locality: locality,
                    Province: province,
                    OpeningHours: hours));
            }

            badRows += csv.BadRows;
            return result;
        }

        private static SourceRowDto? ParseRow(PipeCsvReader csv)
        {
            var id = csv.Get("id_producto");
            var name = csv.Get("productos_descripcion");
            if (id is null || name is null) return null;
            if (!UnitNormalizer.TryParseDecimal(csv.Get("productos_precio_lista"), out var price)) return null;

            decimal? quantity = UnitNormalizer.TryParseDecimal(csv.Get("productos_cantidad_presentacion"), out var q) ? q : null;

            return new SourceRowDto(
                ProductExternalId: id,
                Ean: ResolveEan(id, csv.Get("productos_ean")),
                Name: name,
                Brand: csv.Get("productos_marca"),
                Quantity: quantity,
                Unit: csv.Get("productos_unidad_medida_presentacion"),
                Price: price);
        }

        /// <summary>
        /// En el formato vigente productos_ean es una marca (1 = id_producto es un EAN, 0 = código interno).
        /// En versiones viejas traía el código directamente. Se aceptan las dos formas.
        /// </summary>
        public static string? ResolveEan(string productId, string? eanField)
        {
            var flag = eanField?.Trim();
            if (flag is "1" or "true" or "TRUE" or "True" or "S" or "s") return productId;
            if (flag is null or "" or "0" or "false" or "FALSE" or "False" or "N" or "n") return null;
            return flag;
        }

        private static string? BranchKey(string? comercio, string? bandera, string? sucursal)
            => comercio is null || bandera is null || sucursal is null ? null : $"{comercio}-{bandera}-{sucursal}";

        private static double? ParseCoordinate(string? value)
        {
            if (value is null) return null;
            if (!double.TryParse(value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) return null;
            return d == 0 || double.IsNaN(d) ? null : d;
        }

        private static string? NormalizeUrl(string? url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            url = url.Trim();
            if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) url = "https://" + url;
            return url.Length <= 500 ? url : null;
        }

        #region Descarga

        private async Task<CkanResource> ResolveLatestResourceAsync(CancellationToken ct)
        {
            var package = await _http.GetFromJsonAsync<CkanResponse>(_options.DatasetApiUrl, ct)
                ?? throw new InvalidOperationException("La API del dataset SEPA no devolvió datos.");

            // El zip publicado más recientemente (hay uno por día de la semana que se pisa cada semana)
            return package.Result?.Resources?
                .Where(r => r.Url is not null && r.Url.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(r => r.LastModified ?? r.Created ?? DateTime.MinValue)
                .FirstOrDefault()
                ?? throw new InvalidOperationException("No se encontró ningún zip en el dataset SEPA.");
        }

        private async Task<string> DownloadLatestAsync(CancellationToken ct)
        {
            var resource = await ResolveLatestResourceAsync(ct);

            _logger.LogInformation("Descargando SEPA desde {Url}", resource.Url);

            var path = Path.Combine(Path.GetTempPath(), $"sepa-{DateTime.UtcNow:yyyyMMddHHmmss}.zip");
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromMinutes(_options.DownloadTimeoutMinutes));

            try
            {
                using var response = await _http.GetAsync(resource.Url, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                response.EnsureSuccessStatusCode();
                await using var input = await response.Content.ReadAsStreamAsync(cts.Token);
                await using var output = File.Create(path);
                await input.CopyToAsync(output, cts.Token);
            }
            catch
            {
                TryDelete(path);
                throw;
            }

            return path;
        }

        private void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch (IOException ex) { _logger.LogWarning(ex, "No se pudo borrar el temporal {Path}", path); }
        }

        private sealed class CkanResponse
        {
            [JsonPropertyName("result")] public CkanPackage? Result { get; set; }
        }

        private sealed class CkanPackage
        {
            [JsonPropertyName("resources")] public List<CkanResource>? Resources { get; set; }
        }

        private sealed class CkanResource
        {
            [JsonPropertyName("url")] public string? Url { get; set; }
            [JsonPropertyName("last_modified")] public DateTime? LastModified { get; set; }
            [JsonPropertyName("created")] public DateTime? Created { get; set; }
        }

        #endregion
    }
}
