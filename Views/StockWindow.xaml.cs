using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using Investment_Platform_Project.Model;
using Investment_Platform_Project.ViewModel;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace Investment_Platform_Project.Views
{
    // חלון כרטיס מניה מלא: מציג גרף נרות יפניים ונתוני שוק מפורטים
    public partial class StockWindow : Window
    {
        private readonly StockViewModel _vm = new StockViewModel();
        private readonly Stock _stock;
        private readonly int _days;

        public StockWindow(Stock stock, int lookbackDays = 30)
        {
            InitializeComponent();
            _stock = stock;
            _days = Math.Max(1, lookbackDays);
            ChartTitleText.Text = $"נרות יומיים ({_days}d) // CANDLESTICK";
            ShowBaseStock();
            Loaded += OnLoaded;
        }

        // תצוגה מיידית של נתוני הבסיס של המניה לפני השלמת המידע מהרשת
        private void ShowBaseStock()
        {
            if (_stock == null) return;
            Title = $"{_stock.Symbol} // STOCK TERMINAL";
            StockHeaderText.Text = $"כרטיס מניה // {_stock.Symbol}";
            SymbolText.Text = _stock.Symbol;
            CompanyNameText.Text = _stock.CompanyName;
            SectorText.Text = string.IsNullOrWhiteSpace(_stock.Sector) ? "General" : _stock.Sector;
            PriceText.FlowDirection = FlowDirection.LeftToRight;
            PriceText.Text = $"${_stock.CurrentPrice:N2}";
        }

        // טעינת נתוני המניה המלאים מה-ViewModel ועדכון שדות המסך והגרף
        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_stock == null) return;
            StockDetailsResult d = await _vm.LoadFullStockDetailsAsync(_stock, _days);

            PriceText.Text = $"${d.LivePrice:N2}";
            MarketCapText.Text = FormatCompact(d.MarketCap);
            DayRangeText.Text = $"${d.DayLow:N2} - ${d.DayHigh:N2}";
            VolumeText.Text = d.Volume > 0 ? d.Volume.ToString("N0") : "N/A";
            PeRatioText.Text = d.TrailingPE > 0 ? d.TrailingPE.ToString("F2") : "N/A";

            bool up = d.DailyChangeAmount >= 0;
            DailyChangeText.FlowDirection = FlowDirection.LeftToRight;
            DailyChangeText.Text = $"{(up ? "+" : "-")}${Math.Abs(d.DailyChangeAmount):N2} ({Math.Abs(d.DailyChangePercent):F2}% {(up ? "▲" : "▼")})";
            DailyChangeText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(up ? "#00E676" : "#FF3860"));

            RenderChart(d.Candles);
            ChartStatusText.Text = d.StatusMessage;
        }

        // ציור גרף הנרות היפניים (Candlestick) באמצעות LiveChartsCore
        private void RenderChart(List<CandleItem> candles)
        {
            if (candles == null || candles.Count == 0)
            {
                CandlestickChart.Series = Array.Empty<ISeries>();
                return;
            }

            DateTime anchor = new DateTime(2025, 1, 1);
            List<FinancialPoint> pts = new List<FinancialPoint>(candles.Count);
            List<string> labels = new List<string>(candles.Count);

            for (int i = 0; i < candles.Count; i++)
            {
                CandleItem c = candles[i];
                pts.Add(new FinancialPoint(anchor.AddDays(i), c.High, c.Open, c.Close, c.Low));
                labels.Add(c.DateLabel);
            }

            var axisPaint = new SolidColorPaint(SKColor.Parse("#8B9BB4"));
            var gridPaint = new SolidColorPaint(SKColor.Parse("#1C2636"), 1);
            int step = Math.Max(1, candles.Count / 6);

            CandlestickChart.Series = new ISeries[]
            {
                new CandlesticksSeries<FinancialPoint>
                {
                    Values = pts,
                    UpFill = new SolidColorPaint(SKColor.Parse("#00E676")),
                    UpStroke = new SolidColorPaint(SKColor.Parse("#00E676"), 1.5f),
                    DownFill = new SolidColorPaint(SKColor.Parse("#FF3860")),
                    DownStroke = new SolidColorPaint(SKColor.Parse("#FF3860"), 1.5f),
                    MaxBarWidth = candles.Count <= 15 ? 22 : (candles.Count <= 35 ? 13 : 8)
                }
            };

            CandlestickChart.XAxes = new Axis[]
            {
                new DateTimeAxis(TimeSpan.FromDays(step), dt =>
                {
                    int idx = (int)Math.Round((dt - anchor).TotalDays);
                    return idx >= 0 && idx < labels.Count ? labels[idx] : "";
                })
                { LabelsPaint = axisPaint, SeparatorsPaint = gridPaint, TextSize = 10 }
            };

            CandlestickChart.YAxes = new Axis[]
            {
                new Axis { LabelsPaint = axisPaint, SeparatorsPaint = gridPaint, TextSize = 11, Labeler = v => $"${v:N2}" }
            };
        }

        // עיצוב מספרים גדולים (שווי שוק) ליחידות M / B / T
        private static string FormatCompact(long n) =>
            n <= 0 ? "N/A" :
            n >= 1_000_000_000_000 ? $"${n / 1_000_000_000_000.0:F2}T" :
            n >= 1_000_000_000 ? $"${n / 1_000_000_000.0:F2}B" :
            n >= 1_000_000 ? $"${n / 1_000_000.0:F2}M" : $"${n:N0}";

        private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();
    }
}