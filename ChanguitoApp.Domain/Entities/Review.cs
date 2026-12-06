using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Domain.Entities
{
    public class Review : BaseEntity
    {
        public string? Commentary { get;  set; }
        public int Score { get; set; }

        //Fk
        public User User { get; set; } = null!;
        public Retail Retail { get; set; } = null!;

    }
}
