namespace Investment_Platform_Project.Model
{
    public class PortfolioBalance : BaseEntity
    {
        private int portfolioId;
        private string currency;
        private double initialBalance;
        private double freeBalance;
        private double totalDeposits;
        private double totalWithdrawals;
        private double realizedProfit;
        private string lastUpdated;

        public int PortfolioId { get => portfolioId; set => portfolioId = value; }
        public string Currency { get => currency; set => currency = value; }
        public double InitialBalance { get => initialBalance; set => initialBalance = value; }
        public double FreeBalance { get => freeBalance; set => freeBalance = value; }
        public double TotalDeposits { get => totalDeposits; set => totalDeposits = value; }
        public double TotalWithdrawals { get => totalWithdrawals; set => totalWithdrawals = value; }
        public double RealizedProfit { get => realizedProfit; set => realizedProfit = value; }
        public string LastUpdated { get => lastUpdated; set => lastUpdated = value; }

        public PortfolioBalance(int portfolioId, string currency, double initialBalance, double freeBalance, double totalDeposits, double totalWithdrawals, double realizedProfit, string lastUpdated)
        {
            PortfolioId = portfolioId;
            Currency = currency;
            InitialBalance = initialBalance;
            FreeBalance = freeBalance;
            TotalDeposits = totalDeposits;
            TotalWithdrawals = totalWithdrawals;
            RealizedProfit = realizedProfit;
            LastUpdated = lastUpdated;
        }
    }
}