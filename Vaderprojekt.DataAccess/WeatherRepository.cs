using System;
using System.Collections.Generic;
using System.Linq;
using Vaderprojekt.Core;

namespace Vaderprojekt.DataAccess
{
    public class WeatherRepository
    {
        // ==========================================================
        // PART 1: BASIC REQUIREMENTS (GODKÄNT / PASS)
        // ==========================================================

        // --- 1. TEMPERATURE (Sorted by Hottest or Coldest) ---
        public List<DailyWeatherResult> GetTopTempDays(int limit, string location, bool hottestFirst)
        {
            using (var context = new WeatherContext())
            {
                var query = context.WeatherData
                    .Where(w => w.Location == location)
                    .GroupBy(w => w.Date.Date)
                    .Select(g => new DailyWeatherResult
                    {
                        Date = g.Key,
                        Location = location,
                        Value = g.Average(w => w.Temperature)
                    });

                if (hottestFirst)
                    query = query.OrderByDescending(x => x.Value);
                else
                    query = query.OrderBy(x => x.Value);

                return query.Take(limit).ToList();
            }
        }

        // --- 2. HUMIDITY (Sorted by Driest or Wettest) ---
        public List<DailyWeatherResult> GetTopHumidDays(int limit, string location, bool driestFirst)
        {
            using (var context = new WeatherContext())
            {
                var query = context.WeatherData
                    .Where(w => w.Location == location)
                    .GroupBy(w => w.Date.Date)
                    .Select(g => new DailyWeatherResult
                    {
                        Date = g.Key,
                        Location = location,
                        Value = g.Average(w => w.Humidity)
                    });

                if (driestFirst)
                    query = query.OrderBy(x => x.Value); // Low humidity = Dry
                else
                    query = query.OrderByDescending(x => x.Value); // High humidity = Wet

                return query.Take(limit).ToList();
            }
        }

        // --- 3. MOLD RISK (Sorted by Highest Risk) ---
        public List<DailyWeatherResult> GetMoldRiskList(int limit, string location)
        {
            using (var context = new WeatherContext())
            {
                // Fetch daily averages into memory first (SQL cannot run the C# method)
                var dailyData = context.WeatherData
                    .Where(w => w.Location == location)
                    .GroupBy(w => w.Date.Date)
                    .Select(g => new
                    {
                        Date = g.Key,
                        AvgTemp = g.Average(w => w.Temperature),
                        AvgHum = g.Average(w => w.Humidity)
                    })
                    .ToList();

                var resultList = new List<DailyWeatherResult>();

                // Calculate risk for each day using the Core algorithm
                foreach (var day in dailyData)
                {
                    double risk = MoldCalculator.CalculateMoldIndex(day.AvgTemp, (int)day.AvgHum);

                    resultList.Add(new DailyWeatherResult
                    {
                        Date = day.Date,
                        Location = location,
                        Value = risk
                    });
                }

                // Sort by highest risk
                return resultList.OrderByDescending(x => x.Value).Take(limit).ToList();
            }
        }

        // --- 4. SEASONS (Find Autumn and Winter) ---
        public DateTime? FindSeasonStart(string season)
        {
            using (var context = new WeatherContext())
            {
                // Get all daily average temperatures for "Ute" sorted by date
                var dailyTemps = context.WeatherData
                    .Where(w => w.Location == "Ute")
                    .GroupBy(w => w.Date.Date)
                    .Select(g => new
                    {
                        Date = g.Key,
                        AvgTemp = g.Average(w => w.Temperature)
                    })
                    .OrderBy(x => x.Date)
                    .ToList();

                // Loop through days looking for 5 consecutive days
                for (int i = 0; i < dailyTemps.Count - 5; i++)
                {
                    bool isSeason = true;
                    for (int j = 0; j < 5; j++)
                    {
                        double temp = dailyTemps[i + j].AvgTemp;

                        // Autumn: Temp must be < 10
                        if (season == "Autumn" && temp >= 10.0) isSeason = false;

                        // Winter: Temp must be < 0
                        if (season == "Winter" && temp >= 0.0) isSeason = false;
                    }

                    if (isSeason) return dailyTemps[i].Date;
                }
                return null; // Season not found
            }
        }

        // ==========================================================
        // PART 2: EXTRA REQUIREMENTS (VÄL GODKÄNT / DISTINCTION)
        // ==========================================================

        // --- 5. TEMP DIFFERENCE (In vs Out) ---
        public List<DailyWeatherResult> GetTempDifference(int limit, bool largestDiffFirst)
        {
            using (var context = new WeatherContext())
            {
                // Get Outdoor Averages
                var outData = context.WeatherData
                    .Where(w => w.Location == "Ute")
                    .GroupBy(w => w.Date.Date)
                    .Select(g => new { Date = g.Key, AvgTemp = g.Average(w => w.Temperature) })
                    .ToList();

                // Get Indoor Averages
                var inData = context.WeatherData
                    .Where(w => w.Location == "Inne")
                    .GroupBy(w => w.Date.Date)
                    .Select(g => new { Date = g.Key, AvgTemp = g.Average(w => w.Temperature) })
                    .ToList();

                // Join lists and calculate difference
                var differences = from o in outData
                                  join i in inData on o.Date equals i.Date
                                  select new DailyWeatherResult
                                  {
                                      Date = o.Date,
                                      Location = "Diff",
                                      Value = Math.Abs(i.AvgTemp - o.AvgTemp) // Absolute difference
                                  };

                if (largestDiffFirst)
                    return differences.OrderByDescending(x => x.Value).Take(limit).ToList();
                else
                    return differences.OrderBy(x => x.Value).Take(limit).ToList();
            }
        }

        // --- 6. BALCONY DOOR (Estimated Time Open) ---
        public List<BalconyResult> GetBalconyOpenData(int limit)
        {
            using (var context = new WeatherContext())
            {
                // Fetch all raw data sorted by time
                var allData = context.WeatherData
                    .OrderBy(w => w.Date)
                    .ToList();

                var groupedByDay = allData.GroupBy(w => w.Date.Date);
                var results = new List<BalconyResult>();

                foreach (var dayGroup in groupedByDay)
                {
                    var inReadings = dayGroup.Where(w => w.Location == "Inne").OrderBy(w => w.Date).ToList();
                    double totalOpenTimeMinutes = 0;

                    if (inReadings.Count < 2) continue;

                    for (int i = 1; i < inReadings.Count; i++)
                    {
                        var currentIn = inReadings[i];
                        var prevIn = inReadings[i - 1];

                        // If temp drops significantly (> 0.05 degrees)
                        if (currentIn.Temperature < prevIn.Temperature - 0.05)
                        {
                            TimeSpan duration = currentIn.Date - prevIn.Date;

                            // Only count if gap is reasonable (less than 2 hours)
                            if (duration.TotalMinutes < 120)
                            {
                                totalOpenTimeMinutes += duration.TotalMinutes;
                            }
                        }
                    }

                    results.Add(new BalconyResult
                    {
                        Date = dayGroup.Key,
                        TotalHoursOpen = totalOpenTimeMinutes / 60.0 // Convert minutes to hours
                    });
                }

                return results.OrderByDescending(x => x.TotalHoursOpen).Take(limit).ToList();
            }
        }
    }
}