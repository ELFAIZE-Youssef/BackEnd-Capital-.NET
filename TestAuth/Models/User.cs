namespace TestAuth.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Role { get; set; } = "user";
        public string Name { get; set; } = string.Empty;

        public string? Token { get; set; }
    }

}
