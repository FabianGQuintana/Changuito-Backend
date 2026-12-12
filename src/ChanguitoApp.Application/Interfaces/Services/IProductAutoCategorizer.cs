using ChanguitoApp.Application.DTOs.Product;

namespace ChanguitoApp.Application.Interfaces.Services
{
    /// <summary>
    /// Re-clasifica los productos que siguen en "Sin categorizar": reglas, después marca y después palabras del nombre.
    /// No valida permisos: lo usan el endpoint Admin y la importación automática.
    /// </summary>
    public interface IProductAutoCategorizer
    {
        Task<AutoCategorizeResultDto> RunAsync(bool dryRun, string? modifiedBy, CancellationToken ct = default);
    }
}
