using System;
using ChanguitoApp.Domain.Enums;

namespace ChanguitoApp.Domain.Entities
{
    public class Schedule : BaseEntity
    {
        public required DayOfWeek Day {  get; set; }
        public required TimeOnly Opening { get; set; }
        public required TimeOnly Closing { get; set; }

        //Fk
        public Guid RetailId { get; set; }
        public Retail Retail { get; set; } = null!;
    }
}
