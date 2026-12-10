using ChanguitoApp.Application.DTOs.Import;

namespace ChanguitoApp.Application.Interfaces.Import
{
    public interface IImportService
    {
        /// <summary>Corre una carga completa de la fuente indicada. La usa el worker (sin usuario logueado).</summary>
        /// <param name="force">Correrla aunque la fuente no haya cambiado desde la última corrida exitosa.</param>
        Task<ImportRunResponseDto> RunAsync(string sourceName, bool force = false, CancellationToken ct = default);

        /// <summary>Pide una carga en segundo plano. Solo Admin.</summary>
        ImportEnqueuedDto Enqueue(string sourceName, bool force = false);

        /// <summary>Últimas corridas. Solo Admin.</summary>
        Task<List<ImportRunResponseDto>> GetRunsAsync(int take, CancellationToken ct = default);

        /// <summary>Productos externos sin asociar a un Product. Solo Admin.</summary>
        Task<List<UnmatchedRetailProductDto>> GetUnmatchedAsync(Guid? retailId, int take, CancellationToken ct = default);

        /// <summary>Asocia un producto externo a un Product existente y crea su precio. Solo Admin.</summary>
        Task<UnmatchedRetailProductDto> LinkAsync(Guid retailProductId, LinkRetailProductDto dto, CancellationToken ct = default);
    }
}
