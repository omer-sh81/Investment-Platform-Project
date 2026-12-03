using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using YahooFinanceApi;
using Investment_Platform_Project.Model;

namespace Investment_Platform_Project.ViewModel
{
    public class CandleItem
    {
        public DateTime Date { get; set; }
        public string DateLabel { get; set; }
        public double Open { get; set; }
        public double High { get; set; }
        public double Low { get; set; }
        public double Close { get; set; }
    }

    public class StockSuggestion
    {
        public string Symbol { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public string Exchange { get; set; }
    }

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

    public class StockViewModel
    {
        private readonly DataBaseConnector _connector = new DataBaseConnector();
        private readonly StocksAPIService _apiService = new StocksAPIService();

        public async Task<Stock> GetOrFetchStockAsync(string symbol)
        {
            if (string.IsNullOrWhiteSpace(symbol)) return null;
            string clean = symbol.Trim().ToUpper();

            Stock existing = GetStockFromDb(clean);
            if (existing != null) return existing;

            Stock fetched = await BuildNewStockAsync(clean);
            if (fetched == null || fetched.CurrentPrice <= 0) return null;

            InsertStockToDb(fetched);
            return GetStockFromDb(clean) ?? fetched;
        }

        public Stock GetStockFromDb(string symbol)
        {
            if (string.IsNullOrWhiteSpace(symbol)) return null;
            string clean = symbol.Trim().ToUpper();

            using SqliteConnection conn = _connector.GetConnection();
            conn.Open();
            using SqliteCommand cmd = new SqliteCommand(
                "SELECT stock_id, Symbol, CompanyName, Sector, Currency, CurrentPrice FROM Stocks WHERE UPPER(Symbol) = @Symbol", conn);
            cmd.Parameters.AddWithValue("@Symbol", clean);

            using SqliteDataReader r = cmd.ExecuteReader();
            if (!r.Read()) return null;

            return new Stock(
                r.IsDBNull(1) ? clean : r.GetString(1),
                r.IsDBNull(2) ? "" : r.GetString(2),
                r.IsDBNull(3) ? "General" : r.GetString(3),
                r.IsDBNull(4) ? "USD" : r.GetString(4),
                r.IsDBNull(5) ? 0 : r.GetDouble(5))
            {
                Id = r.IsDBNull(0) ? 0 : r.GetInt32(0)
            };
        }

        private void InsertStockToDb(Stock stock)
        {
            using SqliteConnection conn = _connector.GetConnection();
            conn.Open();
            using SqliteCommand cmd = new SqliteCommand(
                "INSERT INTO Stocks (Symbol, CompanyName, Sector, Currency, CurrentPrice) VALUES (@Symbol, @CompanyName, @Sector, @Currency, @CurrentPrice)", conn);

            cmd.Parameters.AddWithValue("@Symbol", stock.Symbol);
            cmd.Parameters.AddWithValue("@CompanyName", string.IsNullOrWhiteSpace(stock.CompanyName) ? stock.Symbol : stock.CompanyName);
            cmd.Parameters.AddWithValue("@Sector", string.IsNullOrWhiteSpace(stock.Sector) ? "General" : stock.Sector);
            cmd.Parameters.AddWithValue("@Currency", string.IsNullOrWhiteSpace(stock.Currency) ? "USD" : stock.Currency);
            cmd.Parameters.AddWithValue("@CurrentPrice", stock.CurrentPrice);
            cmd.ExecuteNonQuery();
        }

        // חיפוש הצעות טיקרים לפי שם חופשי או סימול
        public async Task<List<StockSuggestion>> SearchTickersAsync(string query)
        {
            List<StockSuggestion> results = new List<StockSuggestion>();
            if (string.IsNullOrWhiteSpace(query)) return results;

            string clean = query.Trim();
            string url = $"https://query1.finance.yahoo.com/v1/finance/search?q={Uri.EscapeDataString(clean)}&quotesCount=8&newsCount=0";

            return await _apiService.FetchAndParseAsync(url, root =>
            {
                List<StockSuggestion> list = new List<StockSuggestion>();
                if (!root.TryGetProperty("quotes", out JsonElement quotes) || quotes.ValueKind != JsonValueKind.Array)
                    return list;

                foreach (JsonElement item in quotes.EnumerateArray())
                {
                    string sym = item.TryGetProperty("symbol", out JsonElement sEl) && sEl.ValueKind == JsonValueKind.String
                        ? sEl.GetString()?.Trim() : null;
                    if (string.IsNullOrWhiteSpace(sym)) continue;

                    string name = sym;
                    if (item.TryGetProperty("longname", out JsonElement lEl) && lEl.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(lEl.GetString()))
                        name = lEl.GetString()!.Trim();
                    else if (item.TryGetProperty("shortname", out JsonElement shEl) && shEl.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(shEl.GetString()))
                        name = shEl.GetString()!.Trim();

                    string type = item.TryGetProperty("quoteType", out JsonElement tEl) && tEl.ValueKind == JsonValueKind.String
                        ? tEl.GetString()?.Trim() ?? "" : "";

                    string exch = item.TryGetProperty("exchDisp", out JsonElement eEl) && eEl.ValueKind == JsonValueKind.String
                        ? eEl.GetString()?.Trim() ?? "" : "";

                    list.Add(new StockSuggestion
                    {
                        Symbol = sym,
                        Name = name,
                        Type = type,
                        Exchange = exch
                    });
                }

                return list;
            }, new List<StockSuggestion>());
        }

        // הרכבת מניה חדשה ב-ViewModel מתוך נתוני ה-API
        private async Task<Stock> BuildNewStockAsync(string symbol)
        {
            string chartUrl = $"https://query1.finance.yahoo.com/v8/finance/chart/{Uri.EscapeDataString(symbol)}?range=1d&interval=1d";

            var metaInfo = await _apiService.FetchAndParseAsync(chartUrl, root =>
            {
                JsonElement meta = root.GetProperty("chart").GetProperty("result")[0].GetProperty("meta");
                double price = meta.TryGetProperty("regularMarketPrice", out JsonElement pEl) && pEl.ValueKind == JsonValueKind.Number
                    ? pEl.GetDouble() : 0;
                string currency = meta.TryGetProperty("currency", out JsonElement cEl) && cEl.ValueKind == JsonValueKind.String
                    ? (cEl.GetString() ?? "USD") : "USD";

                string name = symbol;
                if (meta.TryGetProperty("longName", out JsonElement lEl) && lEl.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(lEl.GetString()))
                    name = lEl.GetString()!;
                else if (meta.TryGetProperty("shortName", out JsonElement sEl) && sEl.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(sEl.GetString()))
                    name = sEl.GetString()!;

                return (Price: price, Name: name, Currency: currency);
            }, (Price: 0.0, Name: symbol, Currency: "USD"));

            if (metaInfo.Price <= 0) return null;

            string sector = await ResolveSectorAsync(symbol);
            return new Stock(symbol, metaInfo.Name, sector, metaInfo.Currency, metaInfo.Price);
        }

        // חילוץ סקטור ב-ViewModel באמצעות קריאה גנרית עם crumb
        private async Task<string> ResolveSectorAsync(string symbol)
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                string crumb = await _apiService.EnsureCrumbAsync(forceRefresh: attempt == 1);
                if (string.IsNullOrWhiteSpace(crumb)) continue;

                string url = $"https://query1.finance.yahoo.com/v10/finance/quoteSummary/{Uri.EscapeDataString(symbol)}?modules=assetProfile&crumb={Uri.EscapeDataString(crumb)}";

                string sector = await _apiService.FetchAndParseAsync(url, root =>
                {
                    JsonElement profile = root
                        .GetProperty("quoteSummary")
                        .GetProperty("result")[0]
                        .GetProperty("assetProfile");

                    if (profile.TryGetProperty("sector", out JsonElement secEl) && secEl.ValueKind == JsonValueKind.String)
                    {
                        string s = secEl.GetString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(s)) return s;
                    }

                    return null;
                }, null);

                if (!string.IsNullOrWhiteSpace(sector))
                    return sector;

                _apiService.InvalidateCrumb();
            }

            return "General";
        }

        // יצירת נרות היסטוריים מתבצעת כולה ב-ViewModel
        private async Task<List<CandleItem>> BuildDailyCandlesAsync(string symbol, int days)
        {
            string range = days <= 10 ? "10d" : (days <= 35 ? "1mo" : "3mo");
            string url = $"https://query1.finance.yahoo.com/v8/finance/chart/{Uri.EscapeDataString(symbol)}?range={range}&interval=1d";

            List<CandleItem> candles = await _apiService.FetchAndParseAsync(url, root =>
            {
                List<CandleItem> list = new List<CandleItem>();
                JsonElement result = root.GetProperty("chart").GetProperty("result")[0];
                JsonElement timestamps = result.GetProperty("timestamp");
                JsonElement quote = result.GetProperty("indicators").GetProperty("quote")[0];

                JsonElement opens = quote.GetProperty("open");
                JsonElement highs = quote.GetProperty("high");
                JsonElement lows = quote.GetProperty("low");
                JsonElement closes = quote.GetProperty("close");

                for (int i = 0; i < timestamps.GetArrayLength(); i++)
                {
                    if (timestamps[i].ValueKind != JsonValueKind.Number ||
                        opens[i].ValueKind != JsonValueKind.Number ||
                        highs[i].ValueKind != JsonValueKind.Number ||
                        lows[i].ValueKind != JsonValueKind.Number ||
                        closes[i].ValueKind != JsonValueKind.Number)
                        continue;

                    double o = opens[i].GetDouble();
                    double h = highs[i].GetDouble();
                    double l = lows[i].GetDouble();
                    double c = closes[i].GetDouble();

                    if (double.IsNaN(o + h + l + c) || o <= 0 || h <= 0 || l <= 0 || c <= 0 || h < l)
                        continue;

                    DateTime dt = DateTimeOffset.FromUnixTimeSeconds(timestamps[i].GetInt64()).ToLocalTime().DateTime;
                    list.Add(new CandleItem
                    {
                        Date = dt,
                        DateLabel = dt.ToString("dd/MM", CultureInfo.InvariantCulture),
                        Open = o,
                        High = h,
                        Low = l,
                        Close = c
                    });
                }

                return list;
            }, new List<CandleItem>());

            return candles.OrderBy(c => c.Date).ToList();
        }

        public async Task<StockDetailsResult> LoadFullStockDetailsAsync(Stock baseStock, int lookbackDays = 30)
        {
            int days = Math.Max(1, lookbackDays);
            StockDetailsResult res = new StockDetailsResult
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

            string sym = baseStock.Symbol.Trim().ToUpper();
            List<CandleItem> candles = await BuildDailyCandlesAsync(sym, days);

            if (candles.Count > 0)
            {
                res.Candles = candles.TakeLast(days).ToList();
                CandleItem last = res.Candles[^1];
                res.LivePrice = last.Close;
                res.DayHigh = last.High;
                res.DayLow = last.Low;
                res.StatusMessage = $"מעודכן ({res.Candles.Count} ימים)";
            }
            else
            {
                res.StatusMessage = "אין נתוני היסטוריה זמינים כרגע";
            }

            await LoadQuoteAsync(sym, res);
            return res;
        }

        private static async Task LoadQuoteAsync(string sym, StockDetailsResult res)
        {
            try
            {
                var secs = await Yahoo.Symbols(sym).Fields(
                    Field.RegularMarketPrice, Field.RegularMarketChange, Field.RegularMarketChangePercent,
                    Field.RegularMarketDayHigh, Field.RegularMarketDayLow, Field.RegularMarketVolume,
                    Field.MarketCap, Field.TrailingPE).QueryAsync();

                if (!secs.TryGetValue(sym, out Security s)) return;

                if (s.RegularMarketPrice > 0) res.LivePrice = s.RegularMarketPrice;
                res.DailyChangeAmount = s.RegularMarketChange;
                res.DailyChangePercent = s.RegularMarketChangePercent;
                if (s.RegularMarketDayHigh > 0) res.DayHigh = s.RegularMarketDayHigh;
                if (s.RegularMarketDayLow > 0) res.DayLow = s.RegularMarketDayLow;
                res.Volume = s.RegularMarketVolume;
                res.MarketCap = s.MarketCap;
                res.TrailingPE = s.TrailingPE;
            }
            catch { }
        }
    }
}