namespace ChanguitoApp.Application.DTOs.User
{
    public class CreateUserDto
    {
        public string Name { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Solo lo usa un Admin al crear usuarios. El registro público
        /// (AuthService.Register) siempre fuerza el rol User.
        /// </summary>
        public Guid? RoleId { get; set; }
    }
}
