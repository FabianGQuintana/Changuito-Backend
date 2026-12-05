using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Domain.Entities
{
    public class Retail : BaseEntity
    {
        public string? DataSource { get; set; }
        public required string Name { get; set; }
        public required string Zone { get; set; }
        public string? URL { get; set; }

        //Navigation Property
        public ICollection<Schedule> Schedules { get; set; } = new List<Schedule>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}
