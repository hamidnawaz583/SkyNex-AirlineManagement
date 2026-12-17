namespace SkyNex.AirlineManagement.Data
{
    public static class DatabaseInitializer
    {
        public static void Initialize()
        {
            using var db = new AirlineDbContext();
            db.Database.EnsureCreated();
        }
    }
}
