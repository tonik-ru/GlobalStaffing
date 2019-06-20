namespace QbOnline.DataItems.QBO
{
    public class QbAccount
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string AccountType { get; set; }
        public string AccountSubType { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }
}
