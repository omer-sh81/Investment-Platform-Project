namespace Investment_Platform_Project.Model
{
    // מייצג פירוט יתרות, הפקדות, משיכות ורווח ממומש של תיק השקעות
    public class PortfolioBalance 
    {
        private int portfolioId; // מזהה התיק
        private string currency; // מטבע היתרה
        private double initialBalance; // יתרה התחלתית
        private double currentBalance; // יתרה פנויה למסחר
        private double totalDeposits; // סך הפקדות
        private double totalWithdrawals; // סך משיכות
        private double realizedProfit; // רווח/הפסד ממומש
        private string lastUpdated; // תאריך עדכון אחרון

        public int PortfolioId { get => portfolioId; set => portfolioId = value; }
        public string Currency { get => currency; set => currency = value; }
        public double InitialBalance { get => initialBalance; set => initialBalance = value; }
        public double CurrentBalance { get => currentBalance; set => currentBalance = value; }
        public double TotalDeposits { get => totalDeposits; set => totalDeposits = value; }
        public double TotalWithdrawals { get => totalWithdrawals; set => totalWithdrawals = value; }
        public double RealizedProfit { get => realizedProfit; set => realizedProfit = value; }
        public string LastUpdated { get => lastUpdated; set => lastUpdated = value; }

        public PortfolioBalance() { }
        public PortfolioBalance(int portfolioId, string currency, double initialBalance, double currentBalance, double totalDeposits, double totalWithdrawals, double realizedProfit, string lastUpdated)
        {
            PortfolioId = portfolioId;
            Currency = currency;
            InitialBalance = initialBalance;
            CurrentBalance = currentBalance;
            TotalDeposits = totalDeposits;
            TotalWithdrawals = totalWithdrawals;
            RealizedProfit = realizedProfit;
            LastUpdated = lastUpdated;
        }
    }
}