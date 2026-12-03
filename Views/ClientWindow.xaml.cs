using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Investment_Platform_Project.Model;
using Investment_Platform_Project.ViewModel;

namespace Investment_Platform_Project.Views
{
    public partial class ClientWindow : Window
    {
        private readonly StockViewModel _stocks = new StockViewModel();
        private readonly PortfolioViewModel _portfolios = new PortfolioViewModel();
        private readonly User _user;

        private Stock _selectedStock;
        private CancellationTokenSource _cts;
        private bool _updatingBox, _busySel, _loadingStock;

        // בנאי ברירת מחדל — מעביר null לבנאי הראשי
        public ClientWindow() : this(null) { }

        // בנאי ראשי: שומר את המשתמש (אם עבר), מאתחל UI וטוען תיקים כשהחלון נטען
        public ClientWindow(object clientContext)
        {
            _user = clientContext as User;
            InitializeComponent();
            if (clientContext != null) ClientHeaderText.Text = $"מסוף לקוח // {clientContext}";

            Loaded += (_, _) =>
            {
                if (_user != null)
                    PortfoliosListBox.ItemsSource = _portfolios.GetUserPortfolios(_user.Id);
            };
        }

        // פתיחת חלון פרטי תיק בבחירת תיק מהרשימה, ומניעת לולאת בחירה חוזרת
        private void OnPortfolioChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_busySel || PortfoliosListBox.SelectedItem is not Portfolio p) return;
            _busySel = true;
            try { new PortfolioWindow(_portfolios.BuildPortfolioSummary(p.Id, p.PortfolioName)) { Owner = this }.ShowDialog(); }
            finally { PortfoliosListBox.SelectedItem = null; _busySel = false; }
        }

        // פתיחת חלון מניה מלא בלחיצה כפולה על כרטיס התצוגה המקדימה
        private void OnCardClick(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount >= 2 && _selectedStock != null)
                new StockWindow(_selectedStock) { Owner = this }.Show();
        }

        // חיפוש הצעות אוטומטי עם השהיית 250ms, ביטול בקשות קודמות וסינון ל-EQUITY ו-ETF (עד 8)
        private async void OnSearchChanged(object sender, TextChangedEventArgs e)
        {
            if (_updatingBox) return;
            _cts?.Cancel();

            string q = StockSearchBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(q)) { SuggestionsPopup.IsOpen = false; return; }

            var cts = new CancellationTokenSource();
            _cts = cts;
            try
            {
                await Task.Delay(250, cts.Token);
                var list = await _stocks.SearchTickersAsync(q);
                if (cts.IsCancellationRequested) return;

                var filtered = list.Where(x => x.Type?.Trim().ToUpperInvariant() is "EQUITY" or "ETF").Take(8).ToList();
                SuggestionsListBox.ItemsSource = filtered;
                SuggestionsPopup.IsOpen = filtered.Count > 0;
            }
            catch (OperationCanceledException) { }
        }

        // הפעלת טעינת מניה בלחיצת Enter בתיבת החיפוש
        private void OnSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            _ = LoadStock(StockSearchBox.Text?.Trim());
        }

        // בחירת הצעה מהרשימה: מעדכן את התיבה בלי להפעיל חיפוש נוסף וטוען את המניה הנבחרת
        private void OnPickSuggestion(object sender, SelectionChangedEventArgs e)
        {
            if (SuggestionsListBox.SelectedItem is not StockSuggestion chosen) return;
            _updatingBox = true;
            StockSearchBox.Text = chosen.Symbol;
            SuggestionsPopup.IsOpen = false;
            SuggestionsListBox.SelectedItem = null;
            _updatingBox = false;
            _ = LoadStock(chosen.Symbol);
        }

        // טוען את נתוני המניה והפרטים החיים ומציג אותם בכרטיס התצוגה המקדימה
        private async Task LoadStock(string query)
        {
            if (_loadingStock || string.IsNullOrWhiteSpace(query)) return;
            _loadingStock = true;
            SuggestionsPopup.IsOpen = false;
            try
            {
                Stock s = await _stocks.GetOrFetchStockAsync(query);
                if (s == null) return;

                _selectedStock = s;
                PreviewTickerText.Text = s.Symbol;
                PreviewCompanyText.Text = s.CompanyName;
                PreviewPriceText.Text = $"${s.CurrentPrice:N2}";
                PreviewMetaText.Text = $"מטבע: {s.Currency ?? "USD"}";

                var d = await _stocks.LoadFullStockDetailsAsync(s, 30);
                if (d?.LivePrice > 0) PreviewPriceText.Text = $"${d.LivePrice:N2}";
                if (d?.Candles is { Count: > 0 })
                    PreviewMetaText.Text = $"מטבע: {s.Currency ?? "USD"}";
            }
            finally { _loadingStock = false; }
        }
    }
}