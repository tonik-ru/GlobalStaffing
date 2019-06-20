namespace QbOnline.DataItems.QBO
{
    public class QbCustomer
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }

        public override string ToString()
        {
            return DisplayName;
        }
    }
}
