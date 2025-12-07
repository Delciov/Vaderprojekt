using System;
using System.ComponentModel.DataAnnotations; // Required for [Key]

namespace Vaderprojekt.Core
{
    public class WeatherData
    {
        [Key] // Primary Key for the Database
        public int Id { get; set; }

        public DateTime Date { get; set; }

        public string Location { get; set; } // "Ute" or "Inne"

        public double Temperature { get; set; }

        public int Humidity { get; set; }
    }
}