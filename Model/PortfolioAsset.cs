namespace Investment_Platform_Project.Model
{
    public class PortfolioAsset : BaseEntity
    {
        private int holdingId;
        private int portfolioId;
        private int stockId;
        private double quantity;
        private double averagePurchasePrice;

        public int HoldingId { get => holdingId; set => holdingId = value; }
        public int PortfolioId { get => portfolioId; set => portfolioId = value; }
        public int StockId { get => stockId; set => stockId = value; }
        public double Quantity { get => quantity; set => quantity = value; }
        public double AveragePurchasePrice { get => averagePurchasePrice; set => averagePurchasePrice = value; }

        public PortfolioAsset(int holdingId, int portfolioId, int stockId, double quantity, double averagePurchasePrice)
        {
            HoldingId = holdingId;
            PortfolioId = portfolioId;
            StockId = stockId;
            Quantity = quantity;
            AveragePurchasePrice = averagePurchasePrice;
        }
    }
}