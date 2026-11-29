using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Investment_Platform_Project.Model
{
    class Action:BaseEntity
    {


            private int userId; // The ID of the user who performed the action
            private int portfolioId; // The ID of the portfolio where the action occurred
            private int stockId; // The ID of the stock involved in the action
            private string actionType; // The type of action (e.g., "Buy", "Sell")
            private double quantityBefore; // The quantity of the stock held before the action
            private double quantityAfter; // The quantity of the stock held after the action
            private double priceAtAction; // The price of the stock at the time of the action
            private double totalValue; // The total monetary value of the action
            private string authorization; // The authorization status or method
            private string actionTime; // The timestamp when the action occurred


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

            public Action(int id, int userId, int portfolioId, int stockId, string actionType, double quantityBefore, double quantityAfter, double priceAtAction, double totalValue, string authorization, string actionTime)
            {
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