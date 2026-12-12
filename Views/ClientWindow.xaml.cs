using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Investment_Platform_Project.Model;
using Investment_Platform_Project.ViewModel;

namespace Investment_Platform_Project.Views
{
    public partial class ClientWindow : Window
    {
        private readonly ClientViewModel _clientVm = new ClientViewModel();
        private readonly ObservableCollection<ChatMessage> _mgrMsgs = new ObservableCollection<ChatMessage>();
        private Client _client;
        private bool _busySel;

        public ClientWindow() : this(null)
        {
        }

        public ClientWindow(object clientContext)
        {
            InitializeComponent();
            ManagerChatList.ItemsSource = _mgrMsgs;

            if (clientContext is User u)
            {
                _client = _clientVm.GetClient(u.Id, includePortfolios: false) ?? (u as Client);
            }

            Loaded += OnWindowLoaded;
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            AiAndStockPanel.SetContextUser(_client);

            if (_client == null)
            {
                return;
            }

            _client.Portfolios = _clientVm.GetPortfolios(_client.Id);
            PortfoliosListBox.ItemsSource = _client.Portfolios;
            LoadManagerChat();
        }

        private void LoadManagerChat()
        {
            if (_client == null)
            {
                return;
            }

            try
            {
                _mgrMsgs.Clear();
                foreach (var m in _clientVm.GetMessages(_client))
                {
                    _mgrMsgs.Add(m);
                }

                if (_mgrMsgs.Count > 0)
                {
                    ManagerChatList.ScrollIntoView(_mgrMsgs[^1]);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"שגיאה בטעינת הודעות: {ex.Message}");
            }
        }

        private void SendManagerMsg()
        {
            string txt = ManagerChatInput.Text?.Trim();
            if (string.IsNullOrWhiteSpace(txt) || _client == null)
            {
                return;
            }

            try
            {
                ManagerChatInput.Clear();
                var saved = _clientVm.SendMessage(_client, txt);
                if (saved == null)
                {
                    return;
                }

                _mgrMsgs.Add(saved);
                ManagerChatList.ScrollIntoView(saved);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"שגיאה בשליחת הודעה: {ex.Message}");
            }
        }

        private void OnSendManagerClick(object sender, RoutedEventArgs e)
        {
            SendManagerMsg();
        }

        private void OnManagerKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                SendManagerMsg();
            }
        }

        private void OnPortfolioChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_busySel || PortfoliosListBox.SelectedItem is not Portfolio p)
            {
                return;
            }

            _busySel = true;
            try
            {
                new PortfolioWindow(_clientVm.BuildPortfolioSummary(p.Id, p.PortfolioName))
                {
                    Owner = this
                }.ShowDialog();
            }
            finally
            {
                PortfoliosListBox.SelectedItem = null;
                _busySel = false;
            }
        }
    }
}