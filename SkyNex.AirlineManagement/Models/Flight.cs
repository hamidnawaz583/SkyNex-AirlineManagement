
using System;

namespace SkyNex.AirlineManagement.Models
{
    public class Flight
    {
        public int FlightId { get; set; }

        public string FlightNumber { get; set; } = string.Empty;

        public string Origin { get; set; } = string.Empty;

        public string Destination { get; set; } = string.Empty;

        public DateTime DepartureTime { get; set; }

        public DateTime ArrivalTime { get; set; }

        public string Status { get; set; } = "Scheduled";

        public string AircraftRegistration { get; set; } = string.Empty;

        public string Gate { get; set; } = string.Empty;
    }
}
