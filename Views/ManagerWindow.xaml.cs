using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Investment_Platform_Project.Model;
using Investment_Platform_Project.ViewModel;

namespace Investment_Platform_Project.Views
{
    public partial class ManagerWindow : Window
    {
        private readonly ManagerViewModel _managerVm = new ManagerViewModel();
        private readonly ObservableCollection<ChatMessage> _chatMsgs = new ObservableCollection<ChatMessage>();
        private Manager _manager;
        private Client _selectedClient;

        public ManagerWindow() : this(null)
        {
        }

        public ManagerWindow(object managerContext)
        {
            InitializeComponent();
            ClientChatList.ItemsSource = _chatMsgs;

            int? managerId = null;

            if (managerContext is int id && id > 0)
            {
                managerId = id;
            }
            else if (managerContext is User user && user.Id > 0)
            {
                managerId = user.Id;
            }

            if (managerId.HasValue)
            {
                _manager = _managerVm.GetManager(managerId.Value, includeClients: false);
            }

            Loaded += OnWindowLoaded;
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            AiAndStockPanel.SetContextUser(_manager);
            LoadClients();
        }

        private void LoadClients()
        {
            if (_manager == null)
            {
                return;
            }

            try
            {
                _manager.ManagedClients = _managerVm.GetManagedClients(_manager);
                ClientsListBox.ItemsSource = _manager.ManagedClients;
                if (_manager.ManagedClients.Count > 0)
                {
                    ClientsListBox.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"שגיאה בטעינת לקוחות: {ex.Message}");
            }
        }

        private void OnClientSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ClientsListBox.SelectedItem is not Client client || _manager == null)
            {
                return;
            }

            _selectedClient = client;
            ActiveChatClientText.Text = $"שיחה עם: {ClientViewModel.GetDisplayName(client)}";
            LoadConversation(client);
        }

        private void OnClientItemDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left || sender is not FrameworkElement el || el.DataContext is not Client client)
            {
                return;
            }

            e.Handled = true;
            _selectedClient = client;
            new ClientWindow(client) { Owner = this }.Show();
        }

        private void LoadConversation(Client client)
        {
            if (_manager == null || client == null)
            {
                return;
            }

            try
            {
                _chatMsgs.Clear();
                foreach (var m in _managerVm.GetClientMessages(_manager, client))
                {
                    _chatMsgs.Add(m);
                }

                if (_chatMsgs.Count > 0)
                {
                    ClientChatList.ScrollIntoView(_chatMsgs[^1]);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"שגיאה בטעינת שיחה: {ex.Message}");
            }
        }

        private void SendClientMessage()
        {
            string txt = ClientChatInput.Text?.Trim();
            if (string.IsNullOrWhiteSpace(txt) || _manager == null || _selectedClient == null)
            {
                return;
            }

            try
            {
                ClientChatInput.Clear();
                var saved = _managerVm.SendMessage(_manager, _selectedClient, txt);
                if (saved == null)
                {
                    return;
                }

                _chatMsgs.Add(saved);
                ClientChatList.ScrollIntoView(saved);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"שגיאה בשליחת הודעה: {ex.Message}");
            }
        }

        private void OnSendClientMsgClick(object sender, RoutedEventArgs e)
        {
            SendClientMessage();
        }

        private void OnClientChatKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                SendClientMessage();
            }
        }
    }
}