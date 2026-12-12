using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Investment_Platform_Project.ViewModel;
using LiveChartsCore;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace Investment_Platform_Project.Views
{
    // חלון פירוט תיק השקעות: מציג סיכום ביצועים, גרף עוגה סקטוריאלי ופירוט מניות במעבר עכבר
    public partial class PortfolioWindow : Window
    {
        private readonly PortfolioSummaryResult _data;
        private string _hoveredSector;

        public PortfolioWindow(PortfolioSummaryResult data)
        {
            InitializeComponent();
            _data = data ?? new PortfolioSummaryResult();
            RenderSummary();
            RenderPieChart();
        }

        // הצגת נתוני הסיכום הכלליים של התיק (שווי, תשואה, רווח/הפסד)
        private void RenderSummary()
        {
            string title = string.IsNullOrWhiteSpace(_data.PortfolioName) ? "תיק השקעות" : _data.PortfolioName;
            Title = title;
            PortfolioTitleHeader.Text = $"{title} // PORTFOLIO OVERVIEW";

            TotalValueText.FlowDirection = FlowDirection.LeftToRight;
            InvestedAmountText.FlowDirection = FlowDirection.LeftToRight;

            TotalValueText.Text = $"${_data.TotalValue:N2}";
            InvestedAmountText.Text = $"${_data.InvestedAmount:N2}";

            SetSignedText(TotalReturnText, _data.ReturnPercent, $"{Math.Abs(_data.ReturnPercent):F2}% {(_data.ReturnPercent >= 0 ? "▲" : "▼")}");
            SetSignedText(TotalProfitLossText, _data.ProfitLoss, $"${Math.Abs(_data.ProfitLoss):N2}");
            SetSignedText(DailyChangeText, 0, "$0.00 (0.00%)");
        }

        // בניית גרף העוגה (LiveCharts2) וחיבור אירועי מעבר עכבר לכל סקטור
        private void RenderPieChart()
        {
            if (!_data.HasHoldings || _data.Sectors.Count == 0)
            {
                SectorPieChart.Series = new List<ISeries>();
                SectorPieChart.Visibility = Visibility.Collapsed;
                EmptyStocksText.Visibility = Visibility.Visible;
                return;
            }

            SectorPieChart.Visibility = Visibility.Visible;
            EmptyStocksText.Visibility = Visibility.Collapsed;

            List<ISeries> series = new List<ISeries>();
            SKTypeface font = SKTypeface.FromFamilyName("Segoe UI");

            foreach (SectorSliceResult sector in _data.Sectors)
            {
                PieSeries<double> slice = new PieSeries<double>
                {
                    Values = new double[] { sector.Percentage },
                    Name = sector.Name,
                    Fill = new SolidColorPaint(SKColor.Parse("#0E1524")),
                    Stroke = _data.IsSingleSector ? null : new SolidColorPaint(SKColors.White, 2),
                    HoverPushout = _data.IsSingleSector ? 0 : 16,
                    DataLabelsPaint = new SolidColorPaint(SKColors.White) { SKTypeface = font },
                    DataLabelsSize = 13,
                    DataLabelsPosition = PolarLabelsPosition.Middle,
                    DataLabelsFormatter = _ => $"{sector.Name} ({sector.Percentage:0.#}%)"
                };

                slice.ChartPointPointerHover += (_, __) =>
                {
                    _hoveredSector = sector.Name;
                    ShowSectorStocks(sector);
                };

                slice.ChartPointPointerHoverLost += (_, __) =>
                {
                    if (_hoveredSector == sector.Name)
                    {
                        _hoveredSector = null;
                        ShowDefaultSummary();
                    }
                };

                series.Add(slice);
            }

            SectorPieChart.Series = series;
        }

        // החלפת הפאנל הימני לרשימת המניות המרכיבות את הסקטור שעליו עומד העכבר
        private void ShowSectorStocks(SectorSliceResult sector)
        {
            DefaultSummaryPanel.Visibility = Visibility.Collapsed;
            SectorStocksPanel.Visibility = Visibility.Visible;
            SectorTitleText.Text = $"סקטור {sector.Name}";
            SectorPercentText.Text = $"{sector.Percentage:0.#}% מהתיק";
            SectorStocksList.Items.Clear();

            foreach (SectorStockResult stock in sector.Stocks)
            {
                bool isPos = stock.ChangePercent >= 0;
                string changeText = $"{(isPos ? "+" : "")}{stock.ChangePercent:F2}% {(isPos ? "▲" : "▼")}";

                Grid rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.8, GridUnitType.Star) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.9, GridUnitType.Star) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.9, GridUnitType.Star) });

                StackPanel nameCol = new StackPanel();
                nameCol.Children.Add(MakeCell(stock.Symbol, Brushes.White, 13, true));
                nameCol.Children.Add(MakeCell(stock.CompanyName, GetBrush("#8F9CAE"), 10, false, false));

                UIElement[] cells =
                {
                    nameCol,
                    MakeCell($"{stock.HoldingPercent:0.#}%", GetBrush("#E0E6ED"), 13, false, true, HorizontalAlignment.Center),
                    MakeCell($"${stock.Price:F2}", Brushes.White, 13, true, true, HorizontalAlignment.Center),
                    MakeCell(changeText, GetBrush(isPos ? "#00E676" : "#FF3860"), 12, true, true, HorizontalAlignment.Left)
                };

                for (int i = 0; i < cells.Length; i++)
                {
                    Grid.SetColumn(cells[i], i);
                    rowGrid.Children.Add(cells[i]);
                }

                SectorStocksList.Items.Add(new ListBoxItem
                {
                    Padding = new Thickness(0),
                    Content = new Border
                    {
                        Background = GetBrush("#0C121F"),
                        BorderBrush = GetBrush("#1F2633"),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(4),
                        Padding = new Thickness(10, 8, 10, 8),
                        Margin = new Thickness(0, 3, 0, 3),
                        Child = rowGrid
                    }
                });
            }
        }

        private void SectorPieChart_MouseLeave(object sender, MouseEventArgs e)
        {
            _hoveredSector = null;
            ShowDefaultSummary();
        }

        private void ShowDefaultSummary()
        {
            SectorStocksPanel.Visibility = Visibility.Collapsed;
            DefaultSummaryPanel.Visibility = Visibility.Visible;
        }

        private void SetSignedText(TextBlock tb, double value, string body)
        {
            bool isPos = value >= 0;
            tb.FlowDirection = FlowDirection.LeftToRight;
            tb.Text = $"{(isPos ? "+" : "-")}{body}";
            tb.Foreground = GetBrush(isPos ? "#00E676" : "#FF3860");
        }

        private SolidColorBrush GetBrush(string hex) =>
            new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));

        private TextBlock MakeCell(string text, Brush color, double size, bool bold, bool mono = true, HorizontalAlignment align = HorizontalAlignment.Right) =>
            new TextBlock
            {
                Text = text,
                Foreground = color,
                FontSize = size,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                FontFamily = new FontFamily(mono ? "Consolas" : "Segoe UI"),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = align,
                FlowDirection = mono ? FlowDirection.LeftToRight : FlowDirection.RightToLeft
            };

        private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();
    }
}