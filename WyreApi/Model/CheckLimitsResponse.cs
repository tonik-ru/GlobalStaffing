namespace WyreApi.Model
{
    public class CheckLimitsResponse
    {
        public double dailyTotalSpent { get; set; }
        public double weeklyTotalSpent { get; set; }
        public double yearlyTotalSpent { get; set; }
        public double dailyTotal { get; set; }
        public double weeklyTotal { get; set; }
        public double yearlyTotal { get; set; }
        public double usdConversionRate { get; set; }

        public string sourceCurrency { get; set; }
        public double dailyRemaining { get; set; }
        public double weeklyRemaining { get; set; }
        public double yearlyRemaining { get; set; }
    }
}
