using System;


namespace ChanguitoApp.Domain.Entities
{
    public class User : BaseEntity
    {
        public required string Name { get; set; }
        public required string LastName { get; set; }
        public int Age { get; set; }
        public required string Email { get; set; }
        public required string PasswordHash { get; set; }

        //Fk
        public Role Role { get; set; } = null!;

        //Navigation Property
        public ICollection<Report> Reports { get; set; } = new List<Report>();
        public ICollection<CustomCategory> CustomCategories { get;  set; }
            = new List<CustomCategory>();
    }
}
