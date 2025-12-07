namespace Vaderprojekt.Core
{
    public static class MoldCalculator
    {
        public static double CalculateMoldIndex(double temp, int humidity)
        {
            // Mold rarely grows if it is freezing or too dry (< 78% humidity)
            if (temp < 0 || humidity < 78)
            {
                return 0.0;
            }

            // Simplified formula: Risk increases with humidity above 78 and temp above 0
            double risk = ((humidity - 78) * (temp / 15.0));

            // Return the risk (ensure it's not negative)
            return risk < 0 ? 0 : risk;
        }
    }
}