namespace Investment_Platform_Project.Model
{
    public class Stock : BaseEntity
    {
        private string symbol;
        private string companyName;
        private string sector;
        private string currency;
        private double currentPrice;

        public string Symbol { get => symbol; set => symbol = value; }
        public string CompanyName { get => companyName; set => companyName = value; }
        public string Sector { get => sector; set => sector = value; }
        public string Currency { get => currency; set => currency = value; }
        public double CurrentPrice { get => currentPrice; set => currentPrice = value; }

        public Stock() { }

        public Stock(string symbol, string companyName, string sector, string currency, double currentPrice)
        {
            Symbol = symbol;
            CompanyName = companyName;
            Sector = sector;
            Currency = currency;
            CurrentPrice = currentPrice;
        }
    }
}