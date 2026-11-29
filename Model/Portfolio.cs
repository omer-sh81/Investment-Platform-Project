using System.Collections.Generic;

namespace Investment_Platform_Project.Model
{
    public class Portfolio : BaseEntity
    {
        public int UserId { get; set; }
        public string PortfolioName { get; set; }
        public double CurrentBalance { get; set; }
        public List<PortfolioAsset> Assets { get; set; } = new List<PortfolioAsset>();

        public Portfolio() { }

        public Portfolio(int portfolioId, int userId, string portfolioName)
        {
            Id = portfolioId;
            UserId = userId;
            PortfolioName = portfolioName;
        }
    }
}