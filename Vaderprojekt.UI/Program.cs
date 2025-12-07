using System;
using System.IO;
using System.Collections.Generic;
using Vaderprojekt.DataAccess;
using Vaderprojekt.Core;

namespace Vaderprojekt.UI
{
    class Program
    {
        static void Main(string[] args)
        {
            // 1. SETUP & IMPORT
            string csvFilePath = "../../../TempFuktData.csv";

            if (!File.Exists(csvFilePath))
            {
                Console.WriteLine("Error: File not found!");
                return;
            }

            var importer = new CsvImporter();
            importer.ImportData(csvFilePath);

            var repo = new WeatherRepository();
            bool appRunning = true;

            // 2. MAIN MENU
            while (appRunning)
            {
                Console.Clear();
                Console.WriteLine("=== WEATHER DATA MASTER (VG EDITION) ===");
                Console.WriteLine("1. Hottest Days (Outdoors)");
                Console.WriteLine("2. Hottest Days (Indoors)");
                Console.WriteLine("3. Driest Days (Outdoors)");
                Console.WriteLine("4. Mold Risk (Outdoors)");
                Console.WriteLine("5. Find Seasons");
                Console.WriteLine("6. Temperature Difference (In vs Out)");
                Console.WriteLine("7. Balcony Door Analysis (Time Open)");
                Console.WriteLine("Q. Quit");
                Console.Write("\nSelect option: ");

                string input = Console.ReadLine().ToUpper();

                switch (input)
                {
                    case "1":
                        var hotOut = repo.GetTopTempDays(5, "Ute", true);
                        PrintData(hotOut, "Hottest Days Outdoors");
                        break;
                    case "2":
                        var hotIn = repo.GetTopTempDays(5, "Inne", true);
                        PrintData(hotIn, "Hottest Days Indoors");
                        break;
                    case "3":
                        var dryOut = repo.GetTopHumidDays(5, "Ute", true);
                        PrintData(dryOut, "Driest Days Outdoors");
                        break;
                    case "4":
                        var moldList = repo.GetMoldRiskList(5, "Ute");
                        PrintData(moldList, "Highest Mold Risk Days");
                        break;
                    case "5":
                        ShowSeasons(repo);
                        break;

                    // --- NEW VG OPTIONS ---
                    case "6":
                        Console.WriteLine("A: Largest Difference");
                        Console.WriteLine("B: Smallest Difference");
                        string subChoice = Console.ReadLine().ToUpper();
                        bool largest = (subChoice == "A");

                        var diffList = repo.GetTempDifference(5, largest);
                        PrintData(diffList, largest ? "Largest Temp Difference" : "Smallest Temp Difference");
                        break;

                    case "7":
                        var balconyList = repo.GetBalconyOpenData(5);
                        Console.Clear();
                        Console.WriteLine("--- Balcony Door Analysis ---");
                        Console.WriteLine("Date\t\tHours Open");
                        Console.WriteLine("-------------------------");
                        foreach (var item in balconyList)
                        {
                            Console.WriteLine($"{item.Date:d}\t{item.TotalHoursOpen:F1} h");
                        }
                        break;

                    case "Q":
                        appRunning = false;
                        break;
                    default:
                        Console.WriteLine("Invalid selection.");
                        break;
                }

                if (appRunning)
                {
                    Console.WriteLine("\nPress any key to return...");
                    Console.ReadKey();
                }
            }
        }

        static void PrintData(List<DailyWeatherResult> list, string title)
        {
            Console.Clear();
            Console.WriteLine($"--- {title} ---");
            Console.WriteLine("Date\t\tValue");
            Console.WriteLine("---------------------");
            foreach (var item in list)
            {
                Console.WriteLine($"{item.Date:d}\t{item.Value:F2}");
            }
        }

        static void ShowSeasons(WeatherRepository repo)
        {
            Console.Clear();
            Console.WriteLine("--- Seasons ---");
            var autumn = repo.FindSeasonStart("Autumn");
            var winter = repo.FindSeasonStart("Winter");

            Console.WriteLine($"Autumn: {(autumn.HasValue ? autumn.Value.ToShortDateString() : "N/A")}");
            Console.WriteLine($"Winter: {(winter.HasValue ? winter.Value.ToShortDateString() : "N/A")}");
        }
    }
}