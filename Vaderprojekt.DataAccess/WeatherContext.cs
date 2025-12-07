using Microsoft.EntityFrameworkCore;
using Vaderprojekt.Core;

namespace Vaderprojekt.DataAccess
{
    public class WeatherContext : DbContext
    {
        // This property represents the table in the database
        public DbSet<WeatherData> WeatherData { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // We configure it to use a local SQLite file named weather.db
            optionsBuilder.UseSqlite("Data Source=weather.db");
        }
    }
}