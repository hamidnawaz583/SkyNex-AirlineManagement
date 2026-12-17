namespace SkyNex.AirlineManagement.Models
{
    public class Alert
    {
        public int Id { get; set; }
        public string Severity { get; set; } = "";
        public string Message { get; set; } = "";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsResolved { get; set; }
    }
}
