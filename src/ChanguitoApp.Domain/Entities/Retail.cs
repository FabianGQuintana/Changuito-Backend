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

        // Cadena a la que pertenece la sucursal ("Carrefour", "ChangoMás"...). Para el ícono por cadena (RF-22).
        public string? Chain { get; set; }

        // Identificador de la sucursal en la fuente externa. Ej. "SEPA:10-3-561" (id_comercio-id_bandera-id_sucursal).
        public string? ExternalId { get; set; }

        //Navigation Property
        public ICollection<Schedule> Schedules { get; set; } = new List<Schedule>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}
