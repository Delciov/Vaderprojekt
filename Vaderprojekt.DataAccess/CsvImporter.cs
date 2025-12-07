using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CsvHelper;
using CsvHelper.Configuration;
using Vaderprojekt.Core;

namespace Vaderprojekt.DataAccess
{
    public class CsvImporter
    {
        public void ImportData(string filePath)
        {
            using (var context = new WeatherContext())
            {
                // 1. Create the database if it doesn't exist
                context.Database.EnsureCreated();

                // 2. Check if we already have data to avoid duplicates
                if (context.WeatherData.Any())
                {
                    Console.WriteLine("Database already contains data. Skipping import.");
                    return;
                }

                Console.WriteLine("Starting CSV import...");

                // 3. Configure CSV Helper
                // CultureInfo.InvariantCulture is crucial because the file uses '.' for decimals
                var config = new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    HasHeaderRecord = false, // The file has no header row like "Date,Temp,Hum"
                    Delimiter = ","
                };

                var validWeatherEntries = new List<WeatherData>();

                using (var reader = new StreamReader(filePath))
                using (var csv = new CsvReader(reader, config))
                {
                    // 4. Read the file row by row
                    while (csv.Read())
                    {
                        try
                        {
                            // 5. Extract raw values
                            // The file columns are: Date (0), Location (1), Temp (2), Humidity (3)
                            string dateString = csv.GetField(0);
                            string location = csv.GetField(1);
                            string tempString = csv.GetField(2);
                            string humidityString = csv.GetField(3);

                            // 6. Convert to correct types
                            // We parse manually to be safe against format errors
                            DateTime date = DateTime.Parse(dateString);

                            // Important: Ensure '.' is treated as decimal separator
                            double temp = double.Parse(tempString, CultureInfo.InvariantCulture);

                            int humidity = int.Parse(humidityString);

                            // 7. Create the object
                            var data = new WeatherData
                            {
                                Date = date,
                                Location = location,
                                Temperature = temp,
                                Humidity = humidity
                            };

                            validWeatherEntries.Add(data);
                        }
                        catch (Exception)
                        {
                            // If a row is bad (e.g., missing data), we catch the error 
                            // and simply continue to the next row without crashing.
                        }
                    }
                }

                // 8. Save everything to the database
                Console.WriteLine($"Found {validWeatherEntries.Count} valid rows.");
                Console.WriteLine("Saving to database... (this might take a moment)");

                context.WeatherData.AddRange(validWeatherEntries);
                context.SaveChanges();

                Console.WriteLine("Import complete!");
            }
        }
    }
}