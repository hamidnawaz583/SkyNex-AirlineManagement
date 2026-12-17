namespace SkyNex.AirlineManagement.Models
{
    public class Gate
    {
        public int Id { get; set; }
        public string GateName { get; set; } = "";
        public string AirportCode { get; set; } = "";
        public string Status { get; set; } = "Available";
    }
}
