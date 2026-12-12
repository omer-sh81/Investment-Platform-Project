using System;
using System.Collections.ObjectModel;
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
    public partial class AiAndStockPanel : UserControl
    {
        private record AiMsgItem(string Sender, string Text, string Time);

        private readonly StockViewModel _stocks = new StockViewModel();
        private readonly ObservableCollection<AiMsgItem> _aiMsgs = new ObservableCollection<AiMsgItem>();

        private User _contextUser;
        private Stock _selectedStock;
        private CancellationTokenSource _cts;
        private bool _updatingBox;
        private bool _loadingStock;

        public AiAndStockPanel()
        {
            InitializeComponent();
            AiChatList.ItemsSource = _aiMsgs;
            AddAiMsg("AI ANALYST", "שלום! אפשר לשאול אותי על מגמות שוק, פיזור סיכונים או ניתוח מניות.");
        }

        public void SetContextUser(User user)
        {
            _contextUser = user;
        }

        private void AddAiMsg(string sender, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            _aiMsgs.Add(new AiMsgItem(sender, text.Trim(), DateTime.Now.ToString("HH:mm")));
            AiChatList.ScrollIntoView(_aiMsgs[^1]);
        }

        private void SendAiMsg()
        {
            string txt = AiChatInput.Text?.Trim();
            if (string.IsNullOrWhiteSpace(txt))
            {
                return;
            }

            AiChatInput.Clear();
            AddAiMsg(ClientViewModel.GetDisplayName(_contextUser), txt);
            AddAiMsg("AI ANALYST", $"קיבלתי את השאלה: \"{txt}\" — מנוע ה-AI יחובר כאן בהמשך.");
        }

        private void OnSendAiClick(object sender, RoutedEventArgs e)
        {
            SendAiMsg();
        }

        private void OnAiKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                SendAiMsg();
            }
        }

        private void OnCardClick(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount >= 2 && _selectedStock != null)
            {
                Window owner = Window.GetWindow(this);
                var win = new StockWindow(_selectedStock);
                if (owner != null)
                {
                    win.Owner = owner;
                }

                win.Show();
            }
        }

        private async void OnSearchChanged(object sender, TextChangedEventArgs e)
        {
            if (_updatingBox)
            {
                return;
            }

            _cts?.Cancel();
            string q = StockSearchBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(q))
            {
                SuggestionsPopup.IsOpen = false;
                return;
            }

            var cts = new CancellationTokenSource();
            _cts = cts;
            try
            {
                await Task.Delay(250, cts.Token);
                var list = await _stocks.SearchTickersAsync(q);
                if (cts.IsCancellationRequested)
                {
                    return;
                }

                var filtered = list.Where(x => x.Type?.Trim().ToUpperInvariant() is "EQUITY" or "ETF").Take(8).ToList();
                SuggestionsListBox.ItemsSource = filtered;
                SuggestionsPopup.IsOpen = filtered.Count > 0;
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void OnSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                _ = LoadStock(StockSearchBox.Text?.Trim());
            }
        }

        private void OnPickSuggestion(object sender, SelectionChangedEventArgs e)
        {
            if (SuggestionsListBox.SelectedItem is not StockSuggestion chosen)
            {
                return;
            }

            _updatingBox = true;
            StockSearchBox.Text = chosen.Symbol;
            SuggestionsPopup.IsOpen = false;
            SuggestionsListBox.SelectedItem = null;
            _updatingBox = false;
            _ = LoadStock(chosen.Symbol);
        }

        private async Task LoadStock(string query)
        {
            if (_loadingStock || string.IsNullOrWhiteSpace(query))
            {
                return;
            }

            _loadingStock = true;
            SuggestionsPopup.IsOpen = false;
            try
            {
                Stock s = await _stocks.GetOrFetchStockAsync(query);
                if (s == null)
                {
                    return;
                }

                _selectedStock = s;
                PreviewTickerText.Text = s.Symbol;
                PreviewCompanyText.Text = s.CompanyName;
                PreviewPriceText.Text = $"${s.CurrentPrice:N2}";
                PreviewMetaText.Text = $"מטבע: {s.Currency ?? "USD"}";

                var d = await _stocks.LoadFullStockDetailsAsync(s, 30);
                if (d?.LivePrice > 0)
                {
                    PreviewPriceText.Text = $"${d.LivePrice:N2}";
                }
            }
            finally
            {
                _loadingStock = false;
            }
        }
    }
}