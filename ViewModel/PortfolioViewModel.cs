using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;
using Investment_Platform_Project.Model;

namespace Investment_Platform_Project.ViewModel
{
    // מודל תוצאה מסוכם של תיק השקעות עבור חלון פירוט התיק וגרף העוגה
    public class PortfolioSummaryResult
    {
        public string PortfolioName { get; set; }
        public double TotalValue { get; set; }
        public double InvestedAmount { get; set; }
        public double ProfitLoss { get; set; }
        public double ReturnPercent { get; set; }
        public bool HasHoldings { get; set; }
        public bool IsSingleSector { get; set; }
        public List<SectorSliceResult> Sectors { get; set; } = new List<SectorSliceResult>();
    }

    // מייצג פלח סקטור בודד בגרף העוגה כולל המניות המרכיבות אותו
    public class SectorSliceResult
    {
        public string Name { get; set; }
        public double Percentage { get; set; }
        public List<SectorStockResult> Stocks { get; set; } = new List<SectorStockResult>();
    }

    // מייצג שורת מניה בודדת בתוך תצוגת פירוט הסקטור
    public class SectorStockResult
    {
        public string Symbol { get; set; }
        public string CompanyName { get; set; }
        public double HoldingPercent { get; set; }
        public double Price { get; set; }
        public double ChangePercent { get; set; }
    }

    // ViewModel לניהול שליפת תיקים וחישוב ביצועים וחלוקה סקטוריאלית
    public class PortfolioViewModel
    {
        private readonly DataBaseConnector _connector = new DataBaseConnector();

        // שליפת כל תיקי ההשקעות של משתמש מסוים כולל אובייקט PortfolioBalance מלא לכל תיק
        public List<Portfolio> GetUserPortfolios(int userId)
        {
            List<Portfolio> portfolios = new List<Portfolio>();

            using (SqliteConnection conn = _connector.GetConnection())
            {
                conn.Open();

                string query = "SELECT portfolio_id, portfolio_name FROM Portfolios WHERE User_Id = @UserId";
                using (SqliteCommand cmd = new SqliteCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UserId", userId);
                    using (SqliteDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            portfolios.Add(new Portfolio
                            {
                                Id = reader.GetInt32(0),
                                UserId = userId,
                                PortfolioName = reader.GetString(1)
                            });
                        }
                    }
                }

                foreach (Portfolio p in portfolios)
                {
                    p.Balance = GetPortfolioBalance(conn, p.Id);
                }
            }

            return portfolios;
        }

        // חישוב סיכום מלא של תיק השקעות: שווי נוכחי, תשואה, רווח/הפסד והתפלגות לפי סקטורים
        public PortfolioSummaryResult BuildPortfolioSummary(int portfolioId, string fallbackName = "תיק השקעות")
        {
            string portfolioName = fallbackName;
            PortfolioBalance balance;
            List<(Stock Stock, PortfolioAsset Asset)> holdings = new List<(Stock, PortfolioAsset)>();

            using (SqliteConnection conn = _connector.GetConnection())
            {
                conn.Open();

                using (SqliteCommand cmd = new SqliteCommand("SELECT portfolio_name FROM Portfolios WHERE portfolio_id = @PortfolioId", conn))
                {
                    cmd.Parameters.AddWithValue("@PortfolioId", portfolioId);
                    using var reader = cmd.ExecuteReader();
                    if (reader.Read()) portfolioName = reader.GetString(0);
                }

                balance = GetPortfolioBalance(conn, portfolioId);

                using (SqliteCommand cmd = new SqliteCommand("SELECT holding_id, stock_id, Quantity, AveragePurchasePrice FROM Portfolio_Assets WHERE portfolio_id = @PortfolioId", conn))
                {
                    cmd.Parameters.AddWithValue("@PortfolioId", portfolioId);
                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        double qty = reader.IsDBNull(2) ? 0 : reader.GetDouble(2);
                        if (qty <= 0) continue;

                        double avgPrice = reader.IsDBNull(3) ? 0 : reader.GetDouble(3);
                        var asset = new PortfolioAsset(reader.GetInt32(0), portfolioId, reader.GetInt32(1), qty, avgPrice);
                        Stock stock = GetStockById(conn, asset.StockId);
                        if (stock != null) holdings.Add((stock, asset));
                    }
                }
            }

            double initialBalance = balance.InitialBalance;
            double currentBalance = balance.CurrentBalance;
            double investedAmount = holdings.Sum(x => x.Asset.Quantity * x.Asset.AveragePurchasePrice);
            double profitLoss = currentBalance - initialBalance;
            double baseAmount = initialBalance > 0 ? initialBalance : (investedAmount > 0 ? investedAmount : 1);
            double returnPercent = (profitLoss / baseAmount) * 100.0;

            // קיבוץ האחזקות לפי סקטור וחישוב משקל יחסי
            var grouped = holdings
                .GroupBy(x => string.IsNullOrWhiteSpace(x.Stock.Sector) ? "General" : x.Stock.Sector)
                .Select(g => new
                {
                    Name = g.Key,
                    Value = g.Sum(x => x.Asset.Quantity * x.Stock.CurrentPrice),
                    Stocks = g.ToList()
                })
                .ToList();

            double totalSectorsValue = grouped.Sum(g => g.Value);

            List<SectorSliceResult> sectors = grouped.Select(g => new SectorSliceResult
            {
                Name = g.Name,
                Percentage = totalSectorsValue > 0 ? (g.Value / totalSectorsValue) * 100.0 : 0,
                Stocks = g.Stocks.Select(s => new SectorStockResult
                {
                    Symbol = s.Stock.Symbol,
                    CompanyName = s.Stock.CompanyName,
                    HoldingPercent = totalSectorsValue > 0 ? ((s.Asset.Quantity * s.Stock.CurrentPrice) / totalSectorsValue) * 100.0 : 0,
                    Price = s.Stock.CurrentPrice,
                    ChangePercent = s.Asset.AveragePurchasePrice > 0
                        ? ((s.Stock.CurrentPrice - s.Asset.AveragePurchasePrice) / s.Asset.AveragePurchasePrice) * 100.0
                        : 0
                }).ToList()
            }).ToList();

            return new PortfolioSummaryResult
            {
                PortfolioName = portfolioName,
                TotalValue = currentBalance,
                InvestedAmount = investedAmount,
                ProfitLoss = profitLoss,
                ReturnPercent = returnPercent,
                HasHoldings = holdings.Count > 0,
                IsSingleSector = sectors.Count == 1,
                Sectors = sectors
            };
        }

        // שליפת רשומת PortfolioBalance מלאה מטבלת Portfolio_Balances
        private PortfolioBalance GetPortfolioBalance(SqliteConnection conn, int portfolioId)
        {
            using var cmd = new SqliteCommand(
                "SELECT InitialBalance, CurrentBalance FROM Portfolio_Balances WHERE portfolio_id = @PortfolioId", conn);
            cmd.Parameters.AddWithValue("@PortfolioId", portfolioId);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                double initBal = reader.IsDBNull(0) ? 0 : reader.GetDouble(0);
                double currBal = reader.IsDBNull(1) ? 0 : reader.GetDouble(1);
                return new PortfolioBalance
                {
                    PortfolioId = portfolioId,
                    Currency = "USD",
                    InitialBalance = initBal,
                    CurrentBalance = currBal
                };
            }

            return new PortfolioBalance { PortfolioId = portfolioId, Currency = "USD" };
        }

        private Stock GetStockById(SqliteConnection conn, int stockId)
        {
            using var cmd = new SqliteCommand("SELECT Symbol, CompanyName, Sector, Currency, CurrentPrice FROM Stocks WHERE stock_id = @StockId", conn);
            cmd.Parameters.AddWithValue("@StockId", stockId);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                string symbol = reader.IsDBNull(0) ? "" : reader.GetString(0);
                string name = reader.IsDBNull(1) ? "" : reader.GetString(1);
                string sector = reader.IsDBNull(2) ? "General" : reader.GetString(2);
                string currency = reader.IsDBNull(3) ? "USD" : reader.GetString(3);
                double price = reader.IsDBNull(4) ? 0 : reader.GetDouble(4);

                return new Stock(symbol, name, sector, currency, price) { Id = stockId };
            }
            return null;
        }
    }
}