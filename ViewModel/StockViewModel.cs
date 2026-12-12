using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Investment_Platform_Project.Model;

namespace Investment_Platform_Project.ViewModel
{
    // מייצג נר מסחר יומי בודד עבור גרף ה-Candlestick
    public class CandleItem
    {
        public DateTime Date { get; set; }
        public string DateLabel { get; set; }
        public double Open { get; set; }
        public double High { get; set; }
        public double Low { get; set; }
        public double Close { get; set; }
        public long Volume { get; set; }
    }

    // מייצג הצעת השלמה אוטומטית בחיפוש מניה
    public class StockSuggestion
    {
        public string Symbol { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public string Exchange { get; set; }
    }

    // תוצאה מרוכזת של כל נתוני המניה המוצגים בחלון StockWindow
    public class StockDetailsResult
    {
        public Stock BaseStock { get; set; }
        public int DaysCount { get; set; } = 30;
        public double LivePrice { get; set; }
        public double DailyChangeAmount { get; set; }
        public double DailyChangePercent { get; set; }
        public double DayHigh { get; set; }
        public double DayLow { get; set; }
        public long Volume { get; set; }
        public long MarketCap { get; set; }
        public double TrailingPE { get; set; }
        public string StatusMessage { get; set; }
        public List<CandleItem> Candles { get; set; } = new List<CandleItem>();
    }

    // ViewModel לניהול מניות: מתווך נקי בין ה-UI, מסד הנתונים המקומי ושירות ה-API
    public class StockViewModel
    {
        private readonly DataBaseConnector _db = new DataBaseConnector();
        private readonly StocksAPIService _api = new StocksAPIService();

        // חיפוש הצעות טיקרים דרך שירות ה-API
        public Task<List<StockSuggestion>> SearchTickersAsync(string query) =>
            _api.SearchTickersAsync(query);

        // שליפת מניה מה-DB המקומי, ואם אינה קיימת — משיכת פרטיה מה-API ושמירתה ב-DB
        public async Task<Stock> GetOrFetchStockAsync(string symbol)
        {
            if (string.IsNullOrWhiteSpace(symbol)) return null;
            string clean = symbol.Trim().ToUpperInvariant();

            Stock existing = GetStockFromDb(clean);
            if (existing != null) return existing;

            var meta = await _api.FetchChartMetaAsync(clean);
            if (meta.Price <= 0) return null;

            string sector = await _api.FetchSectorAsync(clean);
            var created = new Stock(clean, meta.Name, sector, meta.Currency, meta.Price);
            InsertStockToDb(created);
            return GetStockFromDb(clean) ?? created;
        }

        // שליפת מניה קיימת מתוך טבלת Stocks לפי סימול
        public Stock GetStockFromDb(string symbol)
        {
            if (string.IsNullOrWhiteSpace(symbol)) return null;
            string clean = symbol.Trim().ToUpperInvariant();

            using var conn = _db.GetConnection();
            conn.Open();
            using var cmd = new SqliteCommand(
                "SELECT stock_id, Symbol, CompanyName, Sector, Currency, CurrentPrice FROM Stocks WHERE UPPER(Symbol) = @Symbol", conn);
            cmd.Parameters.AddWithValue("@Symbol", clean);

            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;

            return new Stock(
                r.IsDBNull(1) ? clean : r.GetString(1),
                r.IsDBNull(2) ? "" : r.GetString(2),
                r.IsDBNull(3) ? "General" : r.GetString(3),
                r.IsDBNull(4) ? "USD" : r.GetString(4),
                r.IsDBNull(5) ? 0 : r.GetDouble(5))
            { Id = r.IsDBNull(0) ? 0 : r.GetInt32(0) };
        }

        // הוספת מניה חדשה לטבלת Stocks במסד הנתונים
        private void InsertStockToDb(Stock s)
        {
            using var conn = _db.GetConnection();
            conn.Open();
            using var cmd = new SqliteCommand(
                "INSERT INTO Stocks (Symbol, CompanyName, Sector, Currency, CurrentPrice) VALUES (@Symbol, @CompanyName, @Sector, @Currency, @CurrentPrice)", conn);
            cmd.Parameters.AddWithValue("@Symbol", s.Symbol);
            cmd.Parameters.AddWithValue("@CompanyName", string.IsNullOrWhiteSpace(s.CompanyName) ? s.Symbol : s.CompanyName);
            cmd.Parameters.AddWithValue("@Sector", string.IsNullOrWhiteSpace(s.Sector) ? "General" : s.Sector);
            cmd.Parameters.AddWithValue("@Currency", string.IsNullOrWhiteSpace(s.Currency) ? "USD" : s.Currency);
            cmd.Parameters.AddWithValue("@CurrentPrice", s.CurrentPrice);
            cmd.ExecuteNonQuery();
        }

        // טעינת כל נתוני המניה (נרות היסטוריים + נתוני שוק חיים) ועדכון המחיר ב-DB
        public async Task<StockDetailsResult> LoadFullStockDetailsAsync(Stock baseStock, int lookbackDays = 30)
        {
            int days = Math.Max(1, lookbackDays);
            var res = new StockDetailsResult
            {
                BaseStock = baseStock,
                DaysCount = days,
                LivePrice = baseStock?.CurrentPrice ?? 0
            };

            if (baseStock == null || string.IsNullOrWhiteSpace(baseStock.Symbol))
            {
                res.StatusMessage = "מניה לא תקינה";
                return res;
            }

            string sym = baseStock.Symbol.Trim().ToUpperInvariant();
            var candles = await _api.FetchDailyCandlesAsync(sym, days);

            if (candles.Count > 0)
            {
                res.Candles = candles.TakeLast(days).ToList();
                var last = res.Candles[^1];
                res.LivePrice = last.Close;
                res.DayHigh = last.High;
                res.DayLow = last.Low;
                res.Volume = last.Volume;

                if (res.Candles.Count >= 2 && res.Candles[^2].Close > 0)
                {
                    res.DailyChangeAmount = last.Close - res.Candles[^2].Close;
                    res.DailyChangePercent = (res.DailyChangeAmount / res.Candles[^2].Close) * 100.0;
                }
                res.StatusMessage = $"מעודכן ({res.Candles.Count} ימים)";
            }
            else
            {
                res.StatusMessage = "אין נתוני היסטוריה זמינים כרגע";
            }

            await _api.PopulateQuoteDetailsAsync(sym, res);

            // סנכרון המחיר החי מול מסד הנתונים המקומי אם השתנה
            if (res.LivePrice > 0 && Math.Abs(res.LivePrice - baseStock.CurrentPrice) > 0.001)
            {
                baseStock.CurrentPrice = res.LivePrice;
                await _api.UpdateStockPriceAsync(sym, res.LivePrice);
            }

            return res;
        }
    }
}