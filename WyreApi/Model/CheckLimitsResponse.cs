namespace WyreApi.Model
{
    public class CheckLimitsResponse
    {
        public double DailyTotalSpent { get; set; }
        public double WeeklyTotalSpent { get; set; }
        public double YearlyTotalSpent { get; set; }
        public double DailyTotal { get; set; }
        public double WeeklyTotal { get; set; }
        public double YearlyTotal { get; set; }
        public double UsdConversionRate { get; set; }

        public string SourceCurrency { get; set; }
        public double DailyRemaining { get; set; }
        public double WeeklyRemaining { get; set; }
        public double YearlyRemaining { get; set; }
    }
}
