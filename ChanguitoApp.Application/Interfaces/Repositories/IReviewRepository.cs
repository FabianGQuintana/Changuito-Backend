using ChanguitoApp.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface IReviewRepository : IGenericRepository<Review>
    {
        // Reseñas de un comercio (con el usuario que la escribió)
        Task<IEnumerable<Review>> GetByRetailAsync(Guid retailId, CancellationToken ct = default);

        // Reseñas escritas por un usuario
        Task<IEnumerable<Review>> GetByUserAsync(Guid userId, CancellationToken ct = default);

        // Valida que la reseña sea del usuario (para editar o borrar la propia)
        Task<Review?> GetByIdAndUserAsync(Guid id, Guid userId, CancellationToken ct = default);

        // ¿El usuario ya reseñó este comercio?
        Task<Review?> GetByUserAndRetailAsync(Guid userId, Guid retailId, CancellationToken ct = default);

        // Promedio de puntaje de un comercio (0 si no tiene reseñas)
        Task<double> GetAverageScoreAsync(Guid retailId, CancellationToken ct = default);

        // Cantidad de reseñas de un comercio
        Task<int> CountByRetailAsync(Guid retailId, CancellationToken ct = default);
    }
}
