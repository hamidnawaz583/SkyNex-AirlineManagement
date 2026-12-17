
using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using SkyNex.AirlineManagement.Models;

namespace SkyNex.AirlineManagement.Data
{
    public class AirlineDbContext : DbContext
    {
        public DbSet<Flight> Flights => Set<Flight>();
        public DbSet<Aircraft> Aircraft => Set<Aircraft>();
        public DbSet<Airport> Airports => Set<Airport>();
        public DbSet<Gate> Gates => Set<Gate>();
        public DbSet<Alert> Alerts => Set<Alert>();
        public DbSet<User> Users => Set<User>();

        protected override void OnConfiguring(
            DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                string databasePath = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "skynex.db"
                );

                optionsBuilder.UseSqlite(
                    $"Data Source={databasePath}"
                );
            }
        }
    }
}
