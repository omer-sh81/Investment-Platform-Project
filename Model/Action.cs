namespace Investment_Platform_Project.Model
{
    // מייצגת פעולת מסחר (קנייה/מכירה) שבוצעה בתיק השקעות
    public class Action : BaseEntity
    {
        private int userId; // מזהה המשתמש שביצע את הפעולה
        private int portfolioId; // מזהה התיק שבו בוצעה הפעולה
        private int stockId; // מזהה המניה המעורבת בפעולה
        private string actionType; // סוג הפעולה (לדוגמה: "Buy", "Sell")
        private double quantityBefore; // כמות המניות לפני הפעולה
        private double quantityAfter; // כמות המניות אחרי הפעולה
        private double priceAtAction; // מחיר המניה ברגע ביצוע הפעולה
        private double totalValue; // השווי הכספי הכולל של הפעולה
        private string authorization; // סטטוס או שיטת האישור של הפעולה
        private string actionTime; // חותמת הזמן שבה התבצעה הפעולה

        public int UserId { get => userId; set => userId = value; }
        public int PortfolioId { get => portfolioId; set => portfolioId = value; }
        public int StockId { get => stockId; set => stockId = value; }
        public string ActionType { get => actionType; set => actionType = value; }
        public double QuantityBefore { get => quantityBefore; set => quantityBefore = value; }
        public double QuantityAfter { get => quantityAfter; set => quantityAfter = value; }
        public double PriceAtAction { get => priceAtAction; set => priceAtAction = value; }
        public double TotalValue { get => totalValue; set => totalValue = value; }
        public string Authorization { get => authorization; set => authorization = value; }
        public string ActionTime { get => actionTime; set => actionTime = value; }


        public Action(int id, int userId, int portfolioId, int stockId, string actionType, double quantityBefore, double quantityAfter, double priceAtAction, double totalValue, string authorization, string actionTime):base(id)
        {
            Id = id;
            UserId = userId;
            PortfolioId = portfolioId;
            StockId = stockId;
            ActionType = actionType;
            QuantityBefore = quantityBefore;
            QuantityAfter = quantityAfter;
            PriceAtAction = priceAtAction;
            TotalValue = totalValue;
            Authorization = authorization;
            ActionTime = actionTime;
        }
    }
}