using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Investment_Platform_Project.ViewModel;

namespace Investment_Platform_Project
{
    // שירות התקשורת מול Yahoo Finance ועדכון מחירי מניות ב-DB — מרכז את כל ה-HTTP, העוגיות וה-JSON
    public class StocksAPIService
    {
        private readonly DataBaseConnector _db = new DataBaseConnector();

        // לקוח HTTP משותף השומר עוגיות (Cookies) לצורך אימות Crumb מול Yahoo
        private static readonly HttpClient _http = new HttpClient(new HttpClientHandler
        {
            CookieContainer = new CookieContainer(),
            UseCookies = true,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
        })
        { DefaultRequestHeaders = { { "User-Agent", "Mozilla/5.0" } } };

        private static string _crumb;

        // עדכון אסינכרוני של מחיר המניה בטבלת Stocks במסד הנתונים
        public async Task<bool> UpdateStockPriceAsync(string symbol, double newPrice)
        {
            if (string.IsNullOrWhiteSpace(symbol) || newPrice <= 0) return false;
            await Task.Run(() => _db.ExecuteNonQuery(
                "UPDATE Stocks SET CurrentPrice = @Price WHERE UPPER(Symbol) = @Symbol",
                new Dictionary<string, object> { { "@Price", newPrice }, { "@Symbol", symbol.Trim().ToUpperInvariant() } }));
            return true;
        }

        // חיפוש הצעות טיקרים לפי טקסט חופשי (שם חברה או סימול)
        public async Task<List<StockSuggestion>> SearchTickersAsync(string query)
        {
            var list = new List<StockSuggestion>();
            if (string.IsNullOrWhiteSpace(query)) return list;
            var root = await GetJsonAsync($"https://query1.finance.yahoo.com/v1/finance/search?q={Uri.EscapeDataString(query.Trim())}&quotesCount=8&newsCount=0", false);
            if (!root.HasValue || !root.Value.TryGetProperty("quotes", out var quotes) || quotes.ValueKind != JsonValueKind.Array) return list;

            foreach (var it in quotes.EnumerateArray())
            {
                string sym = Str(it, "symbol");
                if (!string.IsNullOrWhiteSpace(sym))
                    list.Add(new StockSuggestion { Symbol = sym, Name = Str(it, "longname") ?? Str(it, "shortname") ?? sym, Type = Str(it, "quoteType") ?? "", Exchange = Str(it, "exchDisp") ?? "" });
            }
            return list;
        }

        // שליפת מטא-דאטה בסיסי של מניה (מחיר, שם חברה ומטבע) מתוך Chart API
        public async Task<(double Price, string Name, string Currency)> FetchChartMetaAsync(string symbol)
        {
            string sym = symbol.Trim().ToUpperInvariant();
            var res = await GetChartResultAsync(sym, "5d");
            if (res.HasValue && res.Value.TryGetProperty("meta", out var m))
                return (Num(m, "regularMarketPrice"), Str(m, "longName") ?? Str(m, "shortName") ?? sym, Str(m, "currency") ?? "USD");
            return (0.0, sym, "USD");
        }

        // שליפת הסקטור העסקי של מניה (דורש אימות Crumb)
        public async Task<string> FetchSectorAsync(string symbol)
        {
            var root = await GetJsonAsync($"https://query1.finance.yahoo.com/v10/finance/quoteSummary/{Uri.EscapeDataString(symbol.Trim().ToUpperInvariant())}?modules=assetProfile&crumb={{crumb}}", true);
            return root.HasValue && FirstObj(root.Value, "quoteSummary", "result", out var it) && it.TryGetProperty("assetProfile", out var p)
                ? Str(p, "sector") ?? "General" : "General";
        }

        // שליפת נרות מסחר יומיים (OHLCV) עבור גרף הנרות היפניים
        public async Task<List<CandleItem>> FetchDailyCandlesAsync(string symbol, int days)
        {
            var list = new List<CandleItem>();
            string range = days <= 7 ? "5d" : (days <= 35 ? "1mo" : "3mo");
            var res = await GetChartResultAsync(symbol.Trim().ToUpperInvariant(), range);
            if (!res.HasValue || !res.Value.TryGetProperty("timestamp", out var ts) || ts.ValueKind != JsonValueKind.Array ||
                !FirstObj(res.Value, "indicators", "quote", out var q)) return list;

            q.TryGetProperty("open", out var oEl); q.TryGetProperty("high", out var hEl);
            q.TryGetProperty("low", out var lEl); q.TryGetProperty("close", out var cEl); q.TryGetProperty("volume", out var vEl);

            int len = ts.GetArrayLength();
            for (int i = 0; i < len; i++)
            {
                if (ts[i].ValueKind != JsonValueKind.Number) continue;
                double c = ArrNum(cEl, i);
                if (c <= 0) continue;

                // השלמת ערכים חסרים מתוך מחיר הסגירה כדי לא לאבד נרות תקינים
                double o = ArrNum(oEl, i); if (o <= 0) o = c;
                double h = ArrNum(hEl, i); if (h <= 0) h = Math.Max(o, c);
                double l = ArrNum(lEl, i); if (l <= 0) l = Math.Min(o, c);
                if (h < l) (h, l) = (l, h);

                long v = (long)ArrNum(vEl, i);
                DateTime dt = DateTimeOffset.FromUnixTimeSeconds(ts[i].GetInt64()).ToLocalTime().DateTime;
                list.Add(new CandleItem { Date = dt, DateLabel = dt.ToString("dd/MM", CultureInfo.InvariantCulture), Open = o, High = h, Low = l, Close = c, Volume = v });
            }
            return list.OrderBy(x => x.Date).ToList();
        }

        // השלמת נתוני מסחר מורחבים (Market Cap, P/E, Volume, טווח יומי) עם fallback ל-quoteSummary
        public async Task PopulateQuoteDetailsAsync(string symbol, StockDetailsResult target)
        {
            string esc = Uri.EscapeDataString(symbol.Trim().ToUpperInvariant());
            var qRoot = await GetJsonAsync($"https://query1.finance.yahoo.com/v7/finance/quote?symbols={esc}&crumb={{crumb}}", true);
            if (qRoot.HasValue && FirstObj(qRoot.Value, "quoteResponse", "result", out var q))
                ApplyQuote(q, target, 1.0, false);

            if (target.MarketCap > 0 && target.TrailingPE > 0) return;

            var sRoot = await GetJsonAsync($"https://query1.finance.yahoo.com/v10/finance/quoteSummary/{esc}?modules=price,summaryDetail&crumb={{crumb}}", true);
            if (sRoot.HasValue && FirstObj(sRoot.Value, "quoteSummary", "result", out var it))
            {
                if (it.TryGetProperty("price", out var p) && p.ValueKind == JsonValueKind.Object) ApplyQuote(p, target, 100.0, false);
                if (it.TryGetProperty("summaryDetail", out var sd) && sd.ValueKind == JsonValueKind.Object) ApplyQuote(sd, target, 1.0, true);
            }
        }

        // שליפת אובייקט result מ-Chart API עם גיבוי בין query1 ל-query2
        private async Task<JsonElement?> GetChartResultAsync(string sym, string range)
        {
            string esc = Uri.EscapeDataString(sym);
            var root = await GetJsonAsync($"https://query1.finance.yahoo.com/v8/finance/chart/{esc}?range={range}&interval=1d", false)
                       ?? await GetJsonAsync($"https://query2.finance.yahoo.com/v8/finance/chart/{esc}?range={range}&interval=1d", false);
            if (!root.HasValue || !FirstObj(root.Value, "chart", "result", out var res)) return null;
            return res;
        }

        // שליחת בקשת HTTP ופירוק JSON מרכזי, כולל ניהול Crumb וניסיון חוזר בעת הצורך
        private static async Task<JsonElement?> GetJsonAsync(string urlTemplate, bool needsCrumb)
        {
            for (int i = 0; i < (needsCrumb ? 2 : 1); i++)
            {
                string url = urlTemplate;
                if (needsCrumb)
                {
                    if (string.IsNullOrWhiteSpace(_crumb) || i == 1)
                    {
                        try
                        {
                            using var _ = await _http.GetAsync("https://fc.yahoo.com");
                            string c = (await _http.GetStringAsync("https://query1.finance.yahoo.com/v1/test/getcrumb")).Trim();
                            _crumb = (!string.IsNullOrWhiteSpace(c) && !c.Contains("Unauthorized", StringComparison.OrdinalIgnoreCase)) ? c : null;
                        }
                        catch { _crumb = null; }
                    }
                    if (string.IsNullOrWhiteSpace(_crumb)) continue;
                    url = url.Replace("{crumb}", Uri.EscapeDataString(_crumb), StringComparison.Ordinal);
                }
                try
                {
                    string json = await _http.GetStringAsync(url);
                    if (!string.IsNullOrWhiteSpace(json)) { using var doc = JsonDocument.Parse(json); return doc.RootElement.Clone(); }
                }
                catch { if (needsCrumb) { _crumb = null; await Task.Delay(150); } }
            }
            return null;
        }

        // מיפוי שדות מתוך אובייקט JSON של Yahoo לתוך StockDetailsResult
        private static void ApplyQuote(JsonElement src, StockDetailsResult r, double mult, bool preferExisting)
        {
            double price = Num(src, "regularMarketPrice"), chg = Num(src, "regularMarketChange"), pct = Num(src, "regularMarketChangePercent") * mult;
            double hi = Num(src, "regularMarketDayHigh") > 0 ? Num(src, "regularMarketDayHigh") : Num(src, "dayHigh");
            double lo = Num(src, "regularMarketDayLow") > 0 ? Num(src, "regularMarketDayLow") : Num(src, "dayLow");
            long vol = (long)(Num(src, "regularMarketVolume") > 0 ? Num(src, "regularMarketVolume") : Num(src, "volume"));
            long mcap = (long)Num(src, "marketCap"); double pe = Num(src, "trailingPE");

            if (price > 0 && (!preferExisting || r.LivePrice <= 0)) r.LivePrice = price;
            if ((Math.Abs(chg) > 0 || Math.Abs(pct) > 0) && (!preferExisting || Math.Abs(r.DailyChangeAmount) <= 0)) { r.DailyChangeAmount = chg; r.DailyChangePercent = pct; }
            if (hi > 0 && (!preferExisting || r.DayHigh <= 0)) r.DayHigh = hi;
            if (lo > 0 && (!preferExisting || r.DayLow <= 0)) r.DayLow = lo;
            if (vol > 0 && (!preferExisting || r.Volume <= 0)) r.Volume = vol;
            if (mcap > 0 && (!preferExisting || r.MarketCap <= 0)) r.MarketCap = mcap;
            if (pe > 0 && (!preferExisting || r.TrailingPE <= 0)) r.TrailingPE = pe;
        }

        private static double ArrNum(JsonElement arr, int i)
        {
            if (arr.ValueKind != JsonValueKind.Array || i >= arr.GetArrayLength() || arr[i].ValueKind != JsonValueKind.Number) return 0;
            double v = arr[i].GetDouble();
            return double.IsNaN(v) || double.IsInfinity(v) ? 0 : v;
        }

        private static bool FirstObj(JsonElement root, string cProp, string aProp, out JsonElement first)
        {
            first = default;
            return root.ValueKind == JsonValueKind.Object && root.TryGetProperty(cProp, out var c) && c.ValueKind == JsonValueKind.Object &&
                   c.TryGetProperty(aProp, out var a) && a.ValueKind == JsonValueKind.Array && a.GetArrayLength() > 0 && (first = a[0]).ValueKind == JsonValueKind.Object;
        }

        private static string Str(JsonElement o, string p) =>
            o.ValueKind == JsonValueKind.Object && o.TryGetProperty(p, out var e) && e.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(e.GetString()) ? e.GetString()!.Trim() : null;

        private static double Num(JsonElement o, string p)
        {
            if (o.ValueKind != JsonValueKind.Object || !o.TryGetProperty(p, out var e)) return 0;
            var t = (e.ValueKind == JsonValueKind.Object && e.TryGetProperty("raw", out var raw)) ? raw : e;
            if (t.ValueKind != JsonValueKind.Number) return 0;
            double v = t.GetDouble();
            return double.IsNaN(v) || double.IsInfinity(v) ? 0 : v;
        }
    }
}