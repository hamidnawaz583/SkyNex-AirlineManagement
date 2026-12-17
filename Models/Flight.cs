namespace SkyNex.AirlineManagement.Models
{
    public class Flight
    {
        public int Id { get; set; }
        public string FlightNumber { get; set; } = "";
        public string Origin { get; set; } = "";
        public string Destination { get; set; } = "";
        public DateTime DepartureTime { get; set; }
        public DateTime ArrivingTime { get; set; }
        public string Status { get; set; } = "Scheduled";
        public string Gate { get; set; } = "";
        public int? AircraftId { get; set; }
    }
}
