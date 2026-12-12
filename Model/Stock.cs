namespace Investment_Platform_Project.Model
{
    // מייצג נייר ערך / מניה במערכת כולל מחיר עדכני וסקטור
    public class Stock : BaseEntity
    {
        private string symbol; // סימול המניה בבורסה (לדוגמה: AAPL)
        private string companyName; // שם החברה המלא
        private string sector; // הסקטור העסקי (לדוגמה: Technology)
        private string currency; // מטבע המסחר (לדוגמה: USD)
        private double currentPrice; // מחיר נוכחי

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