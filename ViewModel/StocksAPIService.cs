using Investment_Platform_Project.ViewModel;
using System.Collections.Generic;
using System.Threading.Tasks;
using YahooFinanceApi;

namespace Investment_Platform_Project
{
    public class StocksAPIService
    {
        private DataBaseConnector dbHelper = new DataBaseConnector();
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
    }
}