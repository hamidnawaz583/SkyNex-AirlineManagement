namespace SkyNex.AirlineManagement.Models
{
    public class User
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Role { get; set; } = "Staff";
        public string PasswordHash { get; set; } = "";
        public string AuthProvider { get; set; } = "Local";
        public string? GoogleSubject { get; set; }
        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public string Username { get => FullName; set => FullName = value; }

        public bool IsActive { get; set; } = true;
    }
}
