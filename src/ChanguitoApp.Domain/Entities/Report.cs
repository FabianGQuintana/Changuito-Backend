using ChanguitoApp.Domain.Enums;

namespace ChanguitoApp.Domain.Entities
{
    public class Report : BaseEntity
    {
        public required StatusReport Status { get; set; }
        public string? Description { get; set; }
        public required decimal NewValue { get; set; }

        // Historial de resolución por un Admin
        public DateTime? ResolvedAtUtc { get; set; }
        public Guid? ResolvedByUserId { get; set; }
        public string? ResolutionNote { get; set; }
        public Guid? GeneratedPriceId { get; set; }

        // Fk
        public Guid UserId { get; set; }
        public User User { get; set; } = null!;
        public Guid PriceId { get; set; }
        public Price Price { get; set; } = null!;

        // Navegaciones opcionales de resolución
        public User? ResolvedByUser { get; set; }
        public Price? GeneratedPrice { get; set; }

        public bool IsPending => Status == StatusReport.Pending;

        public void Resolve(
            StatusReport newStatus,
            Guid resolvedByUserId,
            DateTime resolvedAtUtc,
            string? resolutionNote = null,
            Guid? generatedPriceId = null)
        {
            if (newStatus == StatusReport.Pending)
            {
                throw new InvalidOperationException("Un reporte solo puede resolverse como aprobado o rechazado.");
            }

            Status = newStatus;
            ResolvedByUserId = resolvedByUserId;
            ResolvedAtUtc = resolvedAtUtc;
            ResolutionNote = resolutionNote;
            GeneratedPriceId = generatedPriceId;
        }
    }
}
