using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Domain.Entities
{
    public class Address : BaseEntity
    {
        public required string Latitude { get; set; }
        public required string Longitude { get; set; }
        public required string StreetName { get; set; }
        public required int RetailNumberStreet { get; set; }

        //Fk
        public Guid RetailId { get; set; }
        public Retail Retail { get; set; } = null!;
    }
}
