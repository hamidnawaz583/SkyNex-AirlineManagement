namespace SkyNex.AirlineManagement.Models
{
    public class Airport
    {
        public int Id { get; set; }
        public string AirportCode { get; set; } = "";
        public string AirportName { get; set; } = "";
        public string City { get; set; } = "";
        public string Country { get; set; } = "";
    }
}
