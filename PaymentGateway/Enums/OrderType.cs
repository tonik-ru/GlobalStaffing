namespace PaymentGateway.Enums
{
    public enum OrderType
    {
        Settlement = 1,
        Refund,
        Withdrawal,
        Replenish,
        FeePayment,
    }
}