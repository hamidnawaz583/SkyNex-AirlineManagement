using Microsoft.EntityFrameworkCore;
using SkyNex.AirlineManagement.Data;
using SkyNex.AirlineManagement.Models;

namespace SkyNex.AirlineManagement.Services
{
    public class FlightService
    {
        public async Task<List<Flight>> GetFlightsAsync()
        {
            using var db = new AirlineDbContext();
            return await db.Flights.AsNoTracking().ToListAsync();
        }

        public async Task AddFlightAsync(Flight flight)
        {
            using var db = new AirlineDbContext();
            db.Flights.Add(flight);
            await db.SaveChangesAsync();
        }

        public async Task DeleteFlightAsync(int id)
        {
            using var db = new AirlineDbContext();

            var flight = await db.Flights.FindAsync(id);

            if (flight != null)
            {
                db.Flights.Remove(flight);
                await db.SaveChangesAsync();
            }
        }
    }
}
