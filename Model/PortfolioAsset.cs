namespace Investment_Platform_Project.Model
{
    // מייצג אחזקה של מניה בודדת בתוך תיק השקעות (כמות ומחיר קנייה ממוצע)
    public class PortfolioAsset : BaseEntity
    {
        private int holdingId; // מזהה רשומת האחזקה
        private int portfolioId; // מזהה התיק
        private int stockId; // מזהה המניה
        private double quantity; // כמות יחידות מוחזקות
        private double averagePurchasePrice; // מחיר רכישה ממוצע ליחידה

        public int HoldingId { get => holdingId; set => holdingId = value; }
        public int PortfolioId { get => portfolioId; set => portfolioId = value; }
        public int StockId { get => stockId; set => stockId = value; }
        public double Quantity { get => quantity; set => quantity = value; }
        public double AveragePurchasePrice { get => averagePurchasePrice; set => averagePurchasePrice = value; }


        public PortfolioAsset(int holdingId, int portfolioId, int stockId, double quantity, double averagePurchasePrice) : base(holdingId)
        {
            PortfolioId = portfolioId;
            StockId = stockId;
            Quantity = quantity;
            AveragePurchasePrice = averagePurchasePrice;
        }
    }
}