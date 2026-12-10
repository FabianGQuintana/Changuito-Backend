using ChanguitoApp.Application.DTOs.Import;

namespace ChanguitoApp.Application.Interfaces.Import
{
    /// <summary>
    /// Fuente externa de precios (SEPA, una tienda VTEX...). La implementa Infrastructure:
    /// Application no sabe nada de HTTP, zips ni CSV (RNF-17).
    /// </summary>
    public interface IPriceSource
    {
        /// <summary>Nombre de la fuente: "SEPA", "VTEX:carrefour"...</summary>
        string Name { get; }

        /// <summary>
        /// Identifica la versión publicada de la fuente sin descargarla (ej. URL + fecha del zip del día).
        /// Null si no se puede saber: en ese caso la carga siempre corre.
        /// </summary>
        Task<string?> GetVersionAsync(CancellationToken ct);

        /// <summary>
        /// Devuelve las sucursales de la zona configurada, de a una y con sus filas,
        /// para no cargar toda la fuente en memoria.
        /// </summary>
        IAsyncEnumerable<SourceBranchDto> ReadAsync(CancellationToken ct);
    }
}
