using System;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Text;

namespace ChanguitoApp.Domain.Entities
{
    public class Price : BaseEntity
    {
        public required decimal Value { get; set; }
        public required string Source { get; set; }
        public required string Quantity { get; set; }
        //public string Status { get; set; }

        //Fk
        public Guid RetailId { get; set; }
        public Retail Retail { get; set; } = null!;
        public Guid ProductId { get; set; }
        public Product Product { get; set; } = null!;

        //Navigation Property
        public ICollection<Report> Reports { get; set; } = new List<Report>();
    }
}
