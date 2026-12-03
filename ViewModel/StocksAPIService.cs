using Investment_Platform_Project.ViewModel;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using YahooFinanceApi;

namespace Investment_Platform_Project
{
    public class StocksAPIService
    {
        private readonly DataBaseConnector dbHelper = new DataBaseConnector();

        private static readonly CookieContainer _cookies = new CookieContainer();
        private static readonly HttpClient _http = CreateHttpClient();
        private static string _crumb;

        private static HttpClient CreateHttpClient()
        {
            var handler = new HttpClientHandler
            {
                CookieContainer = _cookies,
                UseCookies = true,
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
            };

            var client = new HttpClient(handler);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0");
            return client;
        }

        public async Task<double> GetStockPriceAsync(string symbol)
        {
            var securities = await Yahoo.Symbols(symbol).Fields(Field.RegularMarketPrice).QueryAsync();
            var stock = securities[symbol];
            return stock[Field.RegularMarketPrice];
        }

        public async Task UpdateStockPrice(string symbol, double newPrice)
        {
            string query = "UPDATE Stocks SET CurrentPrice = @Price WHERE Symbol = @Symbol";
            var parameters = new Dictionary<string, object>
            {
                { "@Price", newPrice },
                { "@Symbol", symbol }
            };
            dbHelper.ExecuteNonQuery(query, parameters);
        }

        // ניהול עוגיות ו-crumb עבור נקודות קצה שדורשות אימות
        public async Task<string> EnsureCrumbAsync(bool forceRefresh = false)
        {
            if (!forceRefresh && !string.IsNullOrWhiteSpace(_crumb))
                return _crumb;

            try
            {
                using var warmup = await _http.GetAsync("https://fc.yahoo.com");
                string crumb = (await _http.GetStringAsync("https://query1.finance.yahoo.com/v1/test/getcrumb")).Trim();
                if (!string.IsNullOrWhiteSpace(crumb) && !crumb.Contains("Unauthorized", StringComparison.OrdinalIgnoreCase))
                {
                    _crumb = crumb;
                    return _crumb;
                }
            }
            catch { }

            return null;
        }

        public void InvalidateCrumb() => _crumb = null;

        // בקשת GET גנרית שמחזירה טקסט גולמי
        public async Task<string> GetRawAsync(string url, string fallback = null)
        {
            try
            {
                return await _http.GetStringAsync(url);
            }
            catch
            {
                return fallback;
            }
        }

        // בקשת GET גנרית שמפרקת JSON ומפעילה פונקציית פירוק חיצונית
        public async Task<T> FetchAndParseAsync<T>(string url, Func<JsonElement, T> parser, T fallback = default)
        {
            try
            {
                string json = await _http.GetStringAsync(url);
                using JsonDocument doc = JsonDocument.Parse(json);
                return parser(doc.RootElement);
            }
            catch
            {
                return fallback;
            }
        }
    }
}