using Microsoft.EntityFrameworkCore;
using SkyNex.AirlineManagement.Data;
using SkyNex.AirlineManagement.Models;

namespace SkyNex.AirlineManagement.Services
{
    public class AircraftService
    {
        public async Task<List<Aircraft>> GetAircraftAsync()
        {
            using var db = new AirlineDbContext();
            return await db.Aircraft.AsNoTracking().ToListAsync();
        }

        public async Task AddAircraftAsync(Aircraft aircraft)
        {
            using var db = new AirlineDbContext();
            db.Aircraft.Add(aircraft);
            await db.SaveChangesAsync();
        }
    }
}
