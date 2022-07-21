namespace CoinChangeApi.Model
{
    public class ErrorMsg
    {
        public string error_code { get; set; }
        public string message { get; set; }
        public object data { get; set; }
    }
}
