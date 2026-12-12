using ChanguitoApp.Application.DTOs.Product;
using ChanguitoApp.Application.Import;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Domain.Entities;
using Microsoft.Extensions.Options;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Categoriza los productos que siguen en "Sin categorizar" en tres pasos, de más a menos preciso:
    /// 1. Reglas de palabras clave y marcas (Import:CategoryRules).
    /// 2. Categoría dominante de la marca, aprendida de los productos ya categorizados.
    /// 3. Palabras del nombre que casi siempre aparecen en una misma categoría.
    /// Los pasos 2 y 3 aprenden también de lo que el paso 1 acaba de clasificar.
    /// </summary>
    public class ProductAutoCategorizer : IProductAutoCategorizer
    {
        /// <summary>Cantidad de nombres de ejemplo por categoría en el resultado.</summary>
        public const int Samples = 5;

        private const string GeneratedCategoryDescription = "Categoría generada automáticamente por reglas de importación.";

        private readonly IUnitOfWork _unitOfWork;
        private readonly ImportOptions _options;

        public ProductAutoCategorizer(IUnitOfWork unitOfWork, IOptions<ImportOptions> options)
        {
            _unitOfWork = unitOfWork;
            _options = options.Value;
        }

        public async Task<AutoCategorizeResultDto> RunAsync(bool dryRun, string? modifiedBy, CancellationToken ct = default)
        {
            var result = new AutoCategorizeResultDto { DryRun = dryRun };

            var classifier = new ProductCategoryClassifier(_options.CategoryRules);
            var brandIndex = new BrandCategoryIndex(_options.BrandInference);
            var wordIndex = new WordCategoryIndex(_options.WordInference);

            var uncategorized = await _unitOfWork.Categories.GetByNameAsync(_options.UncategorizedCategoryName, ct);
            if ((!classifier.HasRules && !brandIndex.Enabled && !wordIndex.Enabled) || uncategorized is null)
            {
                return result;
            }

            var candidates = await _unitOfWork.Products.GetClassificationCandidatesAsync(uncategorized.Id, ct);
            result.Evaluated = candidates.Count;
            if (candidates.Count == 0)
            {
                return result;
            }

            var uncategorizedKey = TextNormalizer.ForComparison(_options.UncategorizedCategoryName);
            string? Usable(string? name) =>
                name is not null && TextNormalizer.ForComparison(name) != uncategorizedKey ? name : null;

            // 1. Reglas
            var items = candidates
                .Select(c => new Item(c, Usable(classifier.Classify(c.Name, c.Brand)), Source.Rule))
                .ToList();

            // 2 y 3 aprenden de lo ya categorizado en la base y de lo que las reglas acaban de resolver
            if (brandIndex.Enabled || wordIndex.Enabled)
            {
                foreach (var sample in await _unitOfWork.Products.GetCategorizedSamplesAsync(uncategorized.Id, ct))
                {
                    brandIndex.Add(sample.Brand, sample.CategoryName);
                    wordIndex.Add(sample.Name, sample.CategoryName);
                }

                foreach (var item in items.Where(i => i.CategoryName is not null))
                {
                    brandIndex.Add(item.Candidate.Brand, item.CategoryName);
                    wordIndex.Add(item.Candidate.Name, item.CategoryName);
                }

                foreach (var item in items.Where(i => i.CategoryName is null))
                {
                    if (Usable(brandIndex.Suggest(item.Candidate.Brand)) is { } byBrand)
                    {
                        item.CategoryName = byBrand;
                        item.Source = Source.Brand;
                    }
                    else if (Usable(wordIndex.Suggest(item.Candidate.Name)) is { } byWords)
                    {
                        item.CategoryName = byWords;
                        item.Source = Source.Words;
                    }
                }
            }

            var existingByKey = new Dictionary<string, Category>(StringComparer.Ordinal);
            foreach (var category in await _unitOfWork.Categories.GetAllAsync(ct))
            {
                existingByKey.TryAdd(TextNormalizer.ForComparison(category.Name), category);
            }

            // Sin tildes ni mayúsculas: la regla "Lácteos" y la categoría "Lacteos" son el mismo grupo
            var groups = items
                .Where(i => i.CategoryName is not null)
                .GroupBy(i => TextNormalizer.ForComparison(i.CategoryName), StringComparer.Ordinal)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key, StringComparer.Ordinal)
                .Select(g =>
                {
                    existingByKey.TryGetValue(g.Key, out var existing);
                    var group = new AutoCategorizeGroupDto
                    {
                        CategoryName = existing?.Name
                            ?? (g.FirstOrDefault(i => i.Source == Source.Rule) ?? g.First()).CategoryName!,
                        CategoryExists = existing is not null,
                        Count = g.Count(),
                        InferredByBrand = g.Count(i => i.Source == Source.Brand),
                        InferredByWords = g.Count(i => i.Source == Source.Words),
                        Samples = g.Select(i => i.Candidate.Name).OrderBy(n => n, StringComparer.Ordinal).Take(Samples).ToList()
                    };
                    return (Group: group, Category: existing, Ids: g.Select(i => i.Candidate.Id).ToList());
                })
                .ToList();

            result.ByCategory = groups.Select(g => g.Group).ToList();
            result.Categorized = groups.Sum(g => g.Group.Count);
            result.InferredByBrand = groups.Sum(g => g.Group.InferredByBrand);
            result.InferredByWords = groups.Sum(g => g.Group.InferredByWords);
            result.StillUncategorized = result.Evaluated - result.Categorized;

            if (dryRun || groups.Count == 0)
            {
                return result;
            }

            await _unitOfWork.BeginTransactionAsync(ct);
            try
            {
                // Las categorías de las reglas que todavía no existen se crean, igual que en la importación
                var createdIds = new Dictionary<string, Guid>(StringComparer.Ordinal);
                foreach (var missing in groups.Where(g => g.Category is null))
                {
                    var created = new Category
                    {
                        Name = TextNormalizer.Truncate(missing.Group.CategoryName, 50),
                        Description = GeneratedCategoryDescription,
                        CreatedBy = modifiedBy
                    };
                    await _unitOfWork.Categories.AddAsync(created, ct);
                    createdIds[missing.Group.CategoryName] = created.Id;
                }

                if (createdIds.Count > 0)
                {
                    await _unitOfWork.SaveAsync(ct);
                }

                var updated = 0;
                foreach (var group in groups)
                {
                    var targetId = group.Category?.Id ?? createdIds[group.Group.CategoryName];
                    var filter = new ProductFilter { Ids = group.Ids, CategoryId = uncategorized.Id };
                    updated += await _unitOfWork.Products.UpdateCategoryAsync(filter, targetId, modifiedBy, ct);
                }

                await _unitOfWork.CommitTransactionAsync(ct);

                // Entre la lectura y el UPDATE alguien pudo mover productos: se informa lo realmente cambiado
                result.Categorized = updated;
                result.StillUncategorized = result.Evaluated - updated;
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync(ct);
                throw;
            }

            return result;
        }

        private enum Source { Rule, Brand, Words }

        private sealed class Item(ProductClassificationCandidate candidate, string? categoryName, Source source)
        {
            public ProductClassificationCandidate Candidate { get; } = candidate;
            public string? CategoryName { get; set; } = categoryName;
            public Source Source { get; set; } = source;
        }
    }
}
