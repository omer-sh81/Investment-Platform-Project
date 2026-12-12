using System.Collections.Generic;

namespace Investment_Platform_Project.Model
{
    // מייצג תיק השקעות של משתמש הכולל יתרה נוכחית ורשימת נכסים
    public class Portfolio : BaseEntity
    {
        public int UserId { get; set; } // מזהה בעל התיק
        public string PortfolioName { get; set; } // שם התיק
        public PortfolioBalance Balance { get; set; } // שווי/יתרה נוכחית בתיק
        public List<PortfolioAsset> Assets { get; set; } = new List<PortfolioAsset>(); // הנכסים המוחזקים בתיק
        
        public Portfolio() { }
        public Portfolio(int portfolioId, int userId, string portfolioName):base(portfolioId)
        {
            UserId = userId;
            PortfolioName = portfolioName;
        }
    }
}