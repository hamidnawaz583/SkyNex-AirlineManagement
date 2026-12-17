namespace SkyNex.AirlineManagement.Models
{
    public class Aircraft
    {
        public int Id { get; set; }
        public string Registration { get; set; } = "";
        public string Model { get; set; } = "";
        public int Capacity { get; set; }
        public string Status { get; set; } = "Available";
        public string Manufacturer { get; set; } = "";
    }
}
