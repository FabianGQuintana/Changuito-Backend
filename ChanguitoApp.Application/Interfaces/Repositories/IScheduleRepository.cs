using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface IScheduleRepository : IGenericRepository<Schedule>
    {
        // Todos los horarios de un comercio ordenados por día y hora de apertura
        Task<IEnumerable<Schedule>> GetByRetailIdAsync(Guid retailId, CancellationToken ct = default);

        // Horarios de un comercio para un día puntual (devuelve colección para soportar horario cortado)
        Task<IEnumerable<Schedule>> GetByRetailIdAndDayAsync(
            Guid retailId,
            DayOfWeek day,
            CancellationToken ct = default);

        // Detalle de un horario con su comercio
        Task<Schedule?> GetByIdWithRetailAsync(Guid id, CancellationToken ct = default);

        // Verifica si la franja horaria se superpone con otra ya cargada ese mismo día para el comercio
        Task<bool> ExistsOverlapAsync(
            Guid retailId,
            DayOfWeek day,
            TimeOnly opening,
            TimeOnly closing,
            Guid? excludeId = null,
            CancellationToken ct = default);
    }
}