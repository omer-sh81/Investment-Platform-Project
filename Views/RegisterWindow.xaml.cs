using System.Windows;
using System.Windows.Controls;
using Investment_Platform_Project.ViewModel;

namespace Investment_Platform_Project.Views
{
    // חלון הרשמת משתמש חדש למערכת
    public partial class RegisterWindow : Window
    {
        private RegisterViewModel viewModel = new RegisterViewModel();

        public RegisterWindow()
        {
            InitializeComponent();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            this.Close();
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            string fname = FNameBox.Text;
            string lname = LNameBox.Text;
            string username = UsernameBox.Text;
            string email = EmailBox.Text;
            string password = RegisterPasswordBox.Password;
            string role = (RoleComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();

            string resultMessage = viewModel.RegisterNewUser(fname, lname, username, email, password, role);

            if (resultMessage == "")
            {
                MessageBox.Show("החשבון נוצר בהצלחה! כעת תוכל להתחבר.", "הרשמה הושלמה");
                new LoginWindow().Show();
                this.Close();
            }
            else
            {
                ErrorTextBlock.Text = resultMessage;
            }
        }
    }
}