namespace QbOnline.DataItems.QBO
{
    public class QbPaymentMethod
    {
        public string Id { get; set; }
        public string Name { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }
}
