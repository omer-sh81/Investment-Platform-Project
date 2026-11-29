using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Investment_Platform_Project.Model;
using Investment_Platform_Project.ViewModel;

namespace Investment_Platform_Project.Views
{
    public partial class ClientWindow : Window
    {
        private readonly User _currentUser;
        private readonly PortfolioViewModel _portfolioViewModel = new PortfolioViewModel();
        private bool _isHandlingSelection;

        public ClientWindow()
        {
            InitializeComponent();
        }

        public ClientWindow(User user) : this()
        {
            _currentUser = user;
            if (_currentUser != null)
            {
                ClientHeaderText.Text = $"מסוף לקוח // {_currentUser.FName} {_currentUser.LName}";
                LoadPortfolios();
            }
        }

        private void LoadPortfolios()
        {
            PortfoliosListBox.Items.Clear();

            if (_currentUser == null)
            {
                return;
            }

            try
            {
                List<Portfolio> portfolios = _portfolioViewModel.GetUserPortfolios(_currentUser.Id);
                foreach (Portfolio p in portfolios)
                {
                    PortfoliosListBox.Items.Add(BuildPortfolioListItem(p));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"שגיאה בטעינת התיקים: {ex.Message}", "שגיאה", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private ListBoxItem BuildPortfolioListItem(Portfolio p)
        {
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock nameBlock = new TextBlock
            {
                Text = p.PortfolioName,
                Foreground = Brushes.White,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };

            TextBlock balanceBlock = new TextBlock
            {
                Text = $"${p.CurrentBalance:N2}",
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E0E6ED")),
                FontSize = 13,
                FontFamily = new FontFamily("Consolas"),
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(15, 0, 0, 0)
            };

            Grid.SetColumn(nameBlock, 0);
            Grid.SetColumn(balanceBlock, 1);
            grid.Children.Add(nameBlock);
            grid.Children.Add(balanceBlock);

            Border border = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0C121F")),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1F2633")),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(12, 10, 12, 10),
                Child = grid
            };

            return new ListBoxItem
            {
                Tag = p,
                Padding = new Thickness(0),
                Margin = new Thickness(0, 3, 0, 3),
                Cursor = Cursors.Hand,
                Content = border
            };
        }

        private void PortfoliosListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isHandlingSelection)
            {
                return;
            }

            if (PortfoliosListBox.SelectedItem is ListBoxItem selectedItem && selectedItem.Tag is Portfolio selectedPortfolio)
            {
                _isHandlingSelection = true;
                try
                {
                    PortfolioSummaryResult summary = _portfolioViewModel.BuildPortfolioSummary(selectedPortfolio.Id, selectedPortfolio.PortfolioName);
                    PortfolioWindow portfolioWin = new PortfolioWindow(summary);
                    portfolioWin.Owner = this;
                    portfolioWin.ShowDialog();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"שגיאה בפתיחת התיק: {ex.Message}", "שגיאה", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    PortfoliosListBox.SelectedItem = null;
                    _isHandlingSelection = false;
                }
            }
        }
    }
}