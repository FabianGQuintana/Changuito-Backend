using System.Globalization;
using System.Text.RegularExpressions;
using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.Import;
using ChanguitoApp.Application.Import;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Import;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Orquesta las cargas automáticas: lee la fuente, normaliza, asocia productos,
    /// agrega precios solo cuando cambian y deja el resumen en ImportRun (RF-30, RF-42).
    /// </summary>
    public partial class ImportService : IImportService
    {
        // Largos máximos de las columnas (ver Configurations)
        private const int ProductNameMax = 100;
        private const int ProductBrandMax = 100;
        private const int RetailNameMax = 100;
        private const int RetailZoneMax = 100;
        private const int StreetMax = 100;
        private const string DefaultBrand = "Sin marca";

        private readonly IUnitOfWork _unitOfWork;
        private readonly IEnumerable<IPriceSource> _sources;
        private readonly IImportQueue _queue;
        private readonly ICurrentUserService _currentUser;
        private readonly ImportOptions _options;
        private readonly IProductAutoCategorizer _autoCategorizer;
        private readonly ILogger<ImportService> _logger;

        public ImportService(
            IUnitOfWork unitOfWork,
            IEnumerable<IPriceSource> sources,
            IImportQueue queue,
            ICurrentUserService currentUser,
            IOptions<ImportOptions> options,
            IProductAutoCategorizer autoCategorizer,
            ILogger<ImportService> logger)
        {
            _unitOfWork = unitOfWork;
            _sources = sources;
            _queue = queue;
            _currentUser = currentUser;
            _options = options.Value;
            _autoCategorizer = autoCategorizer;
            _logger = logger;
        }

        #region Carga

        public async Task<ImportRunResponseDto> RunAsync(string sourceName, bool force = false, CancellationToken ct = default)
        {
            var source = FindSource(sourceName);
            var version = await source.GetVersionAsync(ct);

            // SEPA publica una vez por día: si el archivo es el mismo que ya cargamos, no se procesa de nuevo
            if (!force && version is not null)
            {
                var last = await _unitOfWork.ImportRuns.GetLastSucceededAsync(source.Name, ct);
                if (last?.SourceVersion == version)
                {
                    var skipped = new ImportRun
                    {
                        Source = source.Name,
                        StartedAt = DateTime.UtcNow,
                        FinishedAt = DateTime.UtcNow,
                        RunStatus = ImportRunStatus.Skipped,
                        SourceVersion = version,
                        ErrorMessage = "La fuente no cambió desde la última carga exitosa."
                    };
                    await _unitOfWork.ImportRuns.AddAsync(skipped, ct);
                    await _unitOfWork.SaveAsync(ct);
                    _logger.LogInformation("Importación {Source} salteada: la versión {Version} ya estaba cargada", source.Name, version);
                    return skipped.ToDto();
                }
            }

            var run = new ImportRun
            {
                Source = source.Name,
                StartedAt = DateTime.UtcNow,
                RunStatus = ImportRunStatus.Running,
                SourceVersion = version
            };
            await _unitOfWork.ImportRuns.AddAsync(run, ct);
            await _unitOfWork.SaveAsync(ct);
            _unitOfWork.ClearChangeTracker();

            var stats = new RunStats();
            var failedBranches = new List<string>();
            string? fatalError = null;

            try
            {
                var uncategorizedId = await GetOrCreateUncategorizedAsync(ct);
                var classifier = new ProductCategoryClassifier(_options.CategoryRules);
                var categoryCache = await BuildCategoryCacheAsync(classifier, ct);
                var brandIndex = await BuildBrandIndexAsync(uncategorizedId, ct);
                var matcher = await BuildMatcherAsync(ct);

                await foreach (var branch in source.ReadAsync(ct))
                {
                    stats.RetailsRead++;
                    stats.RowsSkipped += branch.SkippedRows;

                    try
                    {
                        await ImportBranchAsync(source.Name, branch, uncategorizedId, classifier, categoryCache, brandIndex, matcher, stats, ct);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        // Una sucursal con error no corta la corrida
                        _logger.LogError(ex, "Falló la importación de la sucursal {ExternalId}", branch.Retail.ExternalId);
                        failedBranches.Add(branch.Retail.ExternalId);
                        _unitOfWork.ClearChangeTracker();
                        // Los productos y categorías creados en memoria no se guardaron: reconstruir índices
                        categoryCache = await BuildCategoryCacheAsync(classifier, ct);
                        brandIndex = await BuildBrandIndexAsync(uncategorizedId, ct);
                        matcher = await BuildMatcherAsync(ct);
                    }
                }

                await AutoCategorizeAfterImportAsync(source.Name, stats, ct);
            }
            catch (OperationCanceledException)
            {
                fatalError = "Corrida cancelada (se apagó la API o se pidió cancelar).";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falló la importación {Source}", source.Name);
                fatalError = ex.Message;
            }

            _unitOfWork.ClearChangeTracker();
            var status = await ResolveStatusAsync(source.Name, stats, failedBranches, fatalError);

            // Guardar el resumen aunque se haya cancelado
            var saved = await _unitOfWork.ImportRuns.GetByIdAsync(run.Id, CancellationToken.None) ?? run;
            saved.FinishedAt = DateTime.UtcNow;
            saved.RunStatus = status.Status;
            saved.ErrorMessage = status.Message;
            stats.CopyTo(saved);
            await _unitOfWork.SaveAsync(CancellationToken.None);

            _logger.LogInformation(
                "Importación {Source} terminó {Status}: {Retails} sucursales, {Rows} filas, {Products} productos nuevos, {Prices} precios nuevos, {Unchanged} sin cambios, {Unmatched} sin asociar",
                source.Name, status.Status, stats.RetailsRead, stats.RowsRead, stats.ProductsCreated,
                stats.PricesCreated, stats.PricesUnchanged, stats.Unmatched);

            return saved.ToDto();
        }

        // Con todos los productos ya cargados, la marca y las palabras tienen más ejemplos de los que había
        // al crear cada producto: se vuelve a intentar con los que quedaron sin categorizar
        private async Task AutoCategorizeAfterImportAsync(string sourceName, RunStats stats, CancellationToken ct)
        {
            if (!_options.AutoCategorizeAfterImport || stats.ProductsCreated == 0)
            {
                return;
            }

            try
            {
                _unitOfWork.ClearChangeTracker();
                var result = await _autoCategorizer.RunAsync(dryRun: false, modifiedBy: $"import:{sourceName}", ct);
                _logger.LogInformation(
                    "Autocategorización posterior a {Source}: {Categorized} de {Evaluated} productos ({ByBrand} por marca, {ByWords} por palabras), quedan {Remaining} sin categorizar",
                    sourceName, result.Categorized, result.Evaluated, result.InferredByBrand, result.InferredByWords, result.StillUncategorized);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // No invalida la carga: los productos y precios ya están guardados
                _logger.LogWarning(ex, "Falló la autocategorización posterior a la importación {Source}", sourceName);
            }
        }

        private async Task ImportBranchAsync(
            string sourceName,
            SourceBranchDto branch,
            Guid uncategorizedId,
            ProductCategoryClassifier classifier,
            Dictionary<string, Guid> categoryCache,
            BrandCategoryIndex brandIndex,
            ProductMatcher matcher,
            RunStats stats,
            CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            var retail = await UpsertRetailAsync(sourceName, branch.Retail, stats, ct);

            var known = (await _unitOfWork.RetailProducts.GetByRetailAsync(retail.Id, ct))
                .ToDictionary(rp => rp.ExternalId, StringComparer.Ordinal);

            var latestPrices = (await _unitOfWork.Prices.GetLatestByRetailAsync(retail.Id, ct))
                .ToDictionary(p => p.ProductId, p => (p.Value, p.Quantity));

            var seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (var row in branch.Rows)
            {
                if (!seen.Add(row.ProductExternalId) || row.Price <= 0)
                {
                    stats.RowsSkipped++;
                    continue;
                }

                stats.RowsRead++;

                var ean = EanHelper.Normalize(row.Ean);
                var rawName = TextNormalizer.Clean(row.Name) ?? row.ProductExternalId;
                var name = TextNormalizer.ForDisplay(rawName, ProductNameMax);
                var brand = TextNormalizer.ForDisplay(row.Brand, ProductBrandMax);
                if (string.IsNullOrEmpty(brand)) brand = DefaultBrand;
                var presentation = UnitNormalizer.Normalize(row.Quantity, row.Unit, rawName);

                known.TryGetValue(row.ProductExternalId, out var retailProduct);

                var match = matcher.Match(retailProduct?.ProductId, ean, name, brand, presentation.Unit);
                var productId = match.ProductId;

                // Sin match pero con EAN: es un producto nuevo para Changuito
                if (productId is null && ean is not null)
                {
                    var resolvedCategoryId = await ResolveCategoryIdAsync(
                        rawName, brand, uncategorizedId, classifier, categoryCache, brandIndex, ct);

                    var product = new Product
                    {
                        Name = name,
                        Brand = brand,
                        Ean = ean,
                        UnitOfMeasurement = presentation.Unit,
                        Image = string.Empty, // Se completa con el enriquecimiento (VTEX) o a mano
                        CategoryId = resolvedCategoryId
                    };
                    await _unitOfWork.Products.AddAsync(product, ct);
                    matcher.Register(product.Id, ean, name, brand, presentation.Unit);
                    productId = product.Id;
                    stats.ProductsCreated++;
                }

                if (retailProduct is null)
                {
                    retailProduct = new RetailProduct
                    {
                        RetailId = retail.Id,
                        ExternalId = row.ProductExternalId,
                        RawName = TextNormalizer.Truncate(rawName, 300)
                    };
                    await _unitOfWork.RetailProducts.AddAsync(retailProduct, ct);
                    known[row.ProductExternalId] = retailProduct;
                }

                retailProduct.ProductId ??= productId;
                retailProduct.Ean = ean;
                retailProduct.RawName = TextNormalizer.Truncate(rawName, 300);
                retailProduct.RawBrand = TextNormalizer.Clean(row.Brand) is { } b ? TextNormalizer.Truncate(b, 150) : null;
                retailProduct.RawQuantity = row.Quantity;
                retailProduct.RawUnit = TextNormalizer.Clean(row.Unit) is { } u ? TextNormalizer.Truncate(u, 20) : null;
                retailProduct.RawPrice = row.Price;
                retailProduct.LastSeenAt = now;

                if (productId is null)
                {
                    stats.Unmatched++;
                    continue;
                }

                var value = decimal.Round(row.Price, 2);
                var quantity = presentation.QuantityText;

                if (latestPrices.TryGetValue(productId.Value, out var last)
                    && last.Value == value && last.Quantity == quantity)
                {
                    stats.PricesUnchanged++;
                    continue;
                }

                // Price es historial (RF-28): nunca se actualiza, solo se agrega
                await _unitOfWork.Prices.AddAsync(new Price
                {
                    ProductId = productId.Value,
                    RetailId = retail.Id,
                    Value = value,
                    Quantity = quantity,
                    Source = sourceName
                }, ct);
                latestPrices[productId.Value] = (value, quantity);
                stats.PricesCreated++;
            }

            // Un SaveAsync por sucursal (lote de algunos miles de filas) y se suelta el tracking
            await _unitOfWork.SaveAsync(ct);
            _unitOfWork.ClearChangeTracker();
        }

        private async Task<Retail> UpsertRetailAsync(
            string sourceName,
            SourceRetailDto source,
            RunStats stats,
            CancellationToken ct)
        {
            var name = TextNormalizer.Truncate(BuildRetailName(source), RetailNameMax);
            var zone = TextNormalizer.ForDisplay(source.Locality ?? source.Province ?? "Sin zona", RetailZoneMax);
            var chain = TextNormalizer.Clean(source.Chain);

            var retail = await _unitOfWork.Retails.GetByExternalIdAsync(source.ExternalId, ct);
            if (retail is not null)
            {
                // Se actualizan solo los datos que vienen de la fuente; lo que cargó un admin se respeta
                retail.Chain = chain is null ? retail.Chain : TextNormalizer.Truncate(chain, 100);
                retail.URL ??= source.Url;
                return retail;
            }

            retail = new Retail
            {
                Name = name,
                Zone = zone,
                Chain = chain is null ? null : TextNormalizer.Truncate(chain, 100),
                URL = source.Url,
                DataSource = sourceName,
                ExternalId = source.ExternalId
            };
            await _unitOfWork.Retails.AddAsync(retail, ct);
            stats.RetailsCreated++;

            if (source.Latitude.HasValue && source.Longitude.HasValue)
            {
                await _unitOfWork.Addresses.AddAsync(new Address
                {
                    RetailId = retail.Id,
                    Latitude = source.Latitude.Value.ToString("0.######", CultureInfo.InvariantCulture),
                    Longitude = source.Longitude.Value.ToString("0.######", CultureInfo.InvariantCulture),
                    StreetName = TextNormalizer.ForDisplay(source.Street ?? "Sin calle", StreetMax),
                    RetailNumberStreet = ParseStreetNumber(source.Number)
                }, ct);
            }

            foreach (var (day, text) in source.OpeningHours)
            {
                foreach (var (opening, closing) in ParseOpeningHours(text))
                {
                    await _unitOfWork.Schedules.AddAsync(new Schedule
                    {
                        RetailId = retail.Id,
                        Day = day,
                        Opening = opening,
                        Closing = closing
                    }, ct);
                }
            }

            return retail;
        }

        private static string BuildRetailName(SourceRetailDto source)
        {
            var chain = TextNormalizer.Clean(source.Chain);
            var branch = TextNormalizer.Clean(source.Name);
            if (branch is null) return chain ?? source.ExternalId;
            if (chain is null) return branch;
            // Evita "Carrefour Carrefour Centro"
            return branch.StartsWith(chain, StringComparison.OrdinalIgnoreCase) ? branch : $"{chain} {branch}";
        }

        private async Task<Guid> GetOrCreateUncategorizedAsync(CancellationToken ct)
        {
            var category = await _unitOfWork.Categories.GetByNameAsync(_options.UncategorizedCategoryName, ct);
            if (category is not null) return category.Id;

            category = new Category
            {
                Name = _options.UncategorizedCategoryName,
                Description = "Productos de cargas automáticas pendientes de categorizar."
            };
            await _unitOfWork.Categories.AddAsync(category, ct);
            await _unitOfWork.SaveAsync(ct);
            return category.Id;
        }

        private async Task<Dictionary<string, Guid>> BuildCategoryCacheAsync(
            ProductCategoryClassifier classifier,
            CancellationToken ct)
        {
            var cache = new Dictionary<string, Guid>(StringComparer.Ordinal);
            if (!classifier.HasRules)
            {
                return cache;
            }

            var existing = await _unitOfWork.Categories.GetAllAsync(ct);
            foreach (var category in existing)
            {
                var key = TextNormalizer.ForComparison(category.Name);
                if (!string.IsNullOrEmpty(key))
                {
                    cache.TryAdd(key, category.Id);
                }
            }

            return cache;
        }

        private async Task<Guid> ResolveCategoryIdAsync(
            string rawName,
            string brand,
            Guid uncategorizedId,
            ProductCategoryClassifier classifier,
            Dictionary<string, Guid> categoryCache,
            BrandCategoryIndex brandIndex,
            CancellationToken ct)
        {
            // Primero las reglas; si no alcanzan, la categoría dominante de la marca
            var suggestedName = classifier.Classify(rawName, brand);
            if (suggestedName is not null)
            {
                // Lo que clasifican las reglas también enseña a la inferencia por marca durante la misma carga
                brandIndex.Add(brand, suggestedName);
            }
            else
            {
                suggestedName = brandIndex.Suggest(brand);
            }

            if (suggestedName is null)
            {
                return uncategorizedId;
            }

            var key = TextNormalizer.ForComparison(suggestedName);
            if (categoryCache.TryGetValue(key, out var cachedId))
            {
                return cachedId;
            }

            var existing = await _unitOfWork.Categories.GetByNameAsync(suggestedName, ct);
            if (existing is not null)
            {
                categoryCache[key] = existing.Id;
                return existing.Id;
            }

            var created = new Category
            {
                Name = TextNormalizer.Truncate(suggestedName, 50),
                Description = "Categoría generada automáticamente por reglas de importación."
            };
            await _unitOfWork.Categories.AddAsync(created, ct);
            categoryCache[key] = created.Id;
            return created.Id;
        }

        private async Task<BrandCategoryIndex> BuildBrandIndexAsync(Guid uncategorizedId, CancellationToken ct)
        {
            var index = new BrandCategoryIndex(_options.BrandInference);
            if (!index.Enabled)
            {
                return index;
            }

            foreach (var row in await _unitOfWork.Products.GetBrandCategoryCountsAsync(uncategorizedId, ct))
            {
                index.Add(row.Brand, row.CategoryName, row.Count);
            }

            return index;
        }

        private async Task<ProductMatcher> BuildMatcherAsync(CancellationToken ct)
        {
            var eanIndex = await _unitOfWork.Products.GetEanIndexAsync(ct);
            var withoutEan = await _unitOfWork.Products.GetCandidatesWithoutEanAsync(ct);
            return new ProductMatcher(eanIndex, withoutEan);
        }

        private async Task<(ImportRunStatus Status, string? Message)> ResolveStatusAsync(
            string sourceName,
            RunStats stats,
            List<string> failedBranches,
            string? fatalError)
        {
            if (fatalError is not null)
                return (stats.RetailsRead > 0 ? ImportRunStatus.PartiallySucceeded : ImportRunStatus.Failed,
                        TextNormalizer.Truncate(fatalError, 2000));

            if (stats.RowsRead == 0)
                return (ImportRunStatus.Failed,
                        "La fuente no devolvió filas para la zona configurada. Revisar el filtro de provincia o si cambió el formato.");

            var messages = new List<string>();
            var status = ImportRunStatus.Succeeded;

            if (failedBranches.Count > 0)
            {
                status = ImportRunStatus.PartiallySucceeded;
                messages.Add($"Fallaron {failedBranches.Count} sucursales: {string.Join(", ", failedBranches.Take(20))}.");
            }

            var previous = await _unitOfWork.ImportRuns.GetLastSucceededAsync(sourceName, CancellationToken.None);
            if (previous is not null && previous.RowsRead > 0
                && stats.RowsRead * 100L < previous.RowsRead * (long)_options.MinRowsPercentOfPrevious)
            {
                status = ImportRunStatus.PartiallySucceeded;
                messages.Add($"Llegaron {stats.RowsRead} filas contra {previous.RowsRead} de la última corrida exitosa: revisar si cambió la fuente.");
            }

            return (status, messages.Count == 0 ? null : TextNormalizer.Truncate(string.Join(" ", messages), 2000));
        }

        private IPriceSource FindSource(string sourceName)
            => _sources.FirstOrDefault(s => string.Equals(s.Name, sourceName, StringComparison.OrdinalIgnoreCase))
               ?? throw new NotFoundException($"No hay una fuente de importación llamada '{sourceName}'.");

        #endregion

        #region Administración (RF-42)

        public ImportEnqueuedDto Enqueue(string sourceName, bool force = false)
        {
            _currentUser.EnsureAdmin();
            var source = FindSource(sourceName);

            if (!_queue.TryEnqueue(new ImportRequest(source.Name, force)))
                throw new ConflictException($"Ya hay una carga de {source.Name} pendiente.");

            return new ImportEnqueuedDto
            {
                Source = source.Name,
                Message = "Carga encolada. Consultá el resultado en /api/imports/runs."
            };
        }

        public async Task<List<ImportRunResponseDto>> GetRunsAsync(int take, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            var runs = await _unitOfWork.ImportRuns.GetLatestAsync(Math.Clamp(take, 1, 100), ct);
            return runs.ToDtoList();
        }

        public async Task<List<UnmatchedRetailProductDto>> GetUnmatchedAsync(
            Guid? retailId,
            int take,
            CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            var items = await _unitOfWork.RetailProducts.GetUnmatchedAsync(retailId, Math.Clamp(take, 1, 500), ct);
            return items.Select(i => i.ToUnmatchedDto()).ToList();
        }

        public async Task<UnmatchedRetailProductDto> LinkAsync(
            Guid retailProductId,
            LinkRetailProductDto dto,
            CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();

            if (dto is null || dto.ProductId == Guid.Empty)
                throw new ValidationException(nameof(LinkRetailProductDto.ProductId), "El producto (ProductId) es obligatorio.");

            var retailProduct = await _unitOfWork.RetailProducts.GetByIdAsync(retailProductId, ct)
                ?? throw NotFoundException.For("Producto del comercio", retailProductId);

            var product = await _unitOfWork.Products.GetByIdAsync(dto.ProductId, ct)
                ?? throw NotFoundException.For("Producto", dto.ProductId);

            retailProduct.ProductId = product.Id;

            // Si conocemos el último precio, se registra ya (no hace falta esperar a la próxima carga)
            if (retailProduct.RawPrice is > 0)
            {
                var presentation = UnitNormalizer.Normalize(retailProduct.RawQuantity, retailProduct.RawUnit, retailProduct.RawName);
                var latest = await _unitOfWork.Prices.GetLatestAsync(product.Id, retailProduct.RetailId, ct);
                var value = decimal.Round(retailProduct.RawPrice.Value, 2);

                if (latest is null || latest.Value != value || latest.Quantity != presentation.QuantityText)
                {
                    await _unitOfWork.Prices.AddAsync(new Price
                    {
                        ProductId = product.Id,
                        RetailId = retailProduct.RetailId,
                        Value = value,
                        Quantity = presentation.QuantityText,
                        Source = "Manual"
                    }, ct);
                }
            }

            await _unitOfWork.SaveAsync(ct);

            var retail = await _unitOfWork.Retails.GetByIdAsync(retailProduct.RetailId, ct);
            retailProduct.Retail = retail!;
            return retailProduct.ToUnmatchedDto();
        }

        #endregion

        #region Horarios

        // "08:00 a 22:00", "8:30 - 13:00 y 17:00 a 21:00", "08:00 a 13:00 / 16:30 a 21:00"
        [GeneratedRegex(@"(?<h1>\d{1,2})[:.](?<m1>\d{2})\s*(?:hs\.?)?\s*(?:a|-|–|al|hasta)\s*(?<h2>\d{1,2})[:.](?<m2>\d{2})",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex HoursRange();

        /// <summary>Interpreta el texto de horario de SEPA. Devuelve vacío si está cerrado o no se entiende.</summary>
        public static List<(TimeOnly Opening, TimeOnly Closing)> ParseOpeningHours(string? text)
        {
            var result = new List<(TimeOnly, TimeOnly)>();
            if (string.IsNullOrWhiteSpace(text)) return result;

            foreach (Match m in HoursRange().Matches(text))
            {
                if (!TryTime(m.Groups["h1"].Value, m.Groups["m1"].Value, out var open)) continue;
                if (!TryTime(m.Groups["h2"].Value, m.Groups["m2"].Value, out var close)) continue;
                result.Add((open, close));
            }
            return result;
        }

        private static bool TryTime(string h, string m, out TimeOnly time)
        {
            time = default;
            if (!int.TryParse(h, out var hour) || !int.TryParse(m, out var minute)) return false;
            if (hour == 24 && minute == 0) { time = new TimeOnly(23, 59); return true; }
            if (hour is < 0 or > 23 || minute is < 0 or > 59) return false;
            time = new TimeOnly(hour, minute);
            return true;
        }

        private static int ParseStreetNumber(string? number)
        {
            if (string.IsNullOrWhiteSpace(number)) return 0;
            var digits = new string(number.TakeWhile(char.IsAsciiDigit).ToArray());
            return int.TryParse(digits, out var n) ? n : 0;
        }

        #endregion

        private sealed class RunStats
        {
            public int RetailsRead;
            public int RetailsCreated;
            public int RowsRead;
            public int RowsSkipped;
            public int ProductsCreated;
            public int PricesCreated;
            public int PricesUnchanged;
            public int Unmatched;

            public void CopyTo(ImportRun run)
            {
                run.RetailsRead = RetailsRead;
                run.RetailsCreated = RetailsCreated;
                run.RowsRead = RowsRead;
                run.RowsSkipped = RowsSkipped;
                run.ProductsCreated = ProductsCreated;
                run.PricesCreated = PricesCreated;
                run.PricesUnchanged = PricesUnchanged;
                run.Unmatched = Unmatched;
            }
        }
    }
}
