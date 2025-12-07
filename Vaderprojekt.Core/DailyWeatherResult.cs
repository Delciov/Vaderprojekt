using System;

namespace Vaderprojekt.Core
{
    public class DailyWeatherResult
    {
        public DateTime Date { get; set; }

        // This property holds the calculated number (Temp, Humidity, or Risk)
        public double Value { get; set; }

        // This property holds "Ute" or "Inne"
        public string Location { get; set; }
    }
}