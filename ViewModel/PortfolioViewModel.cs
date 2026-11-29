using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;
using Investment_Platform_Project.Model;

namespace Investment_Platform_Project.ViewModel
{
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

    public class SectorSliceResult
    {
        public string Name { get; set; }
        public double Percentage { get; set; }
        public List<SectorStockResult> Stocks { get; set; } = new List<SectorStockResult>();
    }

    public class SectorStockResult
    {
        public string Symbol { get; set; }
        public string CompanyName { get; set; }
        public double HoldingPercent { get; set; }
        public double Price { get; set; }
        public double ChangePercent { get; set; }
    }

    public class PortfolioViewModel
    {
        private readonly DataBaseConnector _connector = new DataBaseConnector();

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
                    p.CurrentBalance = GetCurrentBalance(conn, p.Id);
                }
            }

            return portfolios;
        }

        public PortfolioSummaryResult BuildPortfolioSummary(int portfolioId, string fallbackName = "תיק השקעות")
        {
            string portfolioName = fallbackName;
            double initialBalance = 0;
            double currentBalance = 0;
            List<(Stock Stock, PortfolioAsset Asset)> holdings = new List<(Stock, PortfolioAsset)>();

            using (SqliteConnection conn = _connector.GetConnection())
            {
                conn.Open();

                string pQuery = "SELECT portfolio_name FROM Portfolios WHERE portfolio_id = @PortfolioId";
                using (SqliteCommand cmd = new SqliteCommand(pQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@PortfolioId", portfolioId);
                    using (SqliteDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            portfolioName = reader.GetString(0);
                        }
                    }
                }

                string bQuery = "SELECT InitialBalance, CurrentBalance FROM Portfolio_Balances WHERE portfolio_id = @PortfolioId";
                using (SqliteCommand cmd = new SqliteCommand(bQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@PortfolioId", portfolioId);
                    using (SqliteDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            if (!reader.IsDBNull(0)) initialBalance = reader.GetDouble(0);
                            if (!reader.IsDBNull(1)) currentBalance = reader.GetDouble(1);
                        }
                    }
                }

                string aQuery = "SELECT holding_id, stock_id, Quantity, AveragePurchasePrice FROM Portfolio_Assets WHERE portfolio_id = @PortfolioId";
                using (SqliteCommand cmd = new SqliteCommand(aQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@PortfolioId", portfolioId);
                    using (SqliteDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            double qty = reader.IsDBNull(2) ? 0 : reader.GetDouble(2);
                            if (qty <= 0) continue;

                            double avgPrice = reader.IsDBNull(3) ? 0 : reader.GetDouble(3);
                            PortfolioAsset asset = new PortfolioAsset(reader.GetInt32(0), portfolioId, reader.GetInt32(1), qty, avgPrice);
                            Stock stock = GetStockById(conn, asset.StockId);
                            if (stock != null)
                            {
                                holdings.Add((stock, asset));
                            }
                        }
                    }
                }
            }

            double investedAmount = holdings.Sum(x => x.Asset.Quantity * x.Asset.AveragePurchasePrice);
            double profitLoss = currentBalance - initialBalance;
            double baseAmount = initialBalance > 0 ? initialBalance : (investedAmount > 0 ? investedAmount : 1);
            double returnPercent = (profitLoss / baseAmount) * 100.0;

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

        private double GetCurrentBalance(SqliteConnection conn, int portfolioId)
        {
            string query = "SELECT CurrentBalance FROM Portfolio_Balances WHERE portfolio_id = @PortfolioId";
            using (SqliteCommand cmd = new SqliteCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@PortfolioId", portfolioId);
                object result = cmd.ExecuteScalar();
                return (result == null || result == DBNull.Value) ? 0 : Convert.ToDouble(result);
            }
        }

        private Stock GetStockById(SqliteConnection conn, int stockId)
        {
            string query = "SELECT Symbol, CompanyName, Sector, Currency, CurrentPrice FROM Stocks WHERE stock_id = @StockId";
            using (SqliteCommand cmd = new SqliteCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@StockId", stockId);
                using (SqliteDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        string symbol = reader.IsDBNull(0) ? "" : reader.GetString(0);
                        string name = reader.IsDBNull(1) ? "" : reader.GetString(1);
                        string sector = reader.IsDBNull(2) ? "General" : reader.GetString(2);
                        string currency = reader.IsDBNull(3) ? "USD" : reader.GetString(3);
                        double price = reader.IsDBNull(4) ? 0 : reader.GetDouble(4);

                        Stock stock = new Stock(symbol, name, sector, currency, (int)Math.Round(price));
                        stock.Id = stockId;
                        return stock;
                    }
                }
            }

            return null;
        }
    }
}