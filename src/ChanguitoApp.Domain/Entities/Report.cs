using ChanguitoApp.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Domain.Entities
{
    public class Report : BaseEntity
    {
        public required StatusReport Status { get; set; }
        public string? Description { get; set; }
        public required decimal NewValue { get; set; }

        //Fk
        public Guid UserId { get; set; }
        public User User { get; set; } = null!;
        public Guid PriceId { get; set; }
        public Price Price { get; set; } = null!;


    }
}
