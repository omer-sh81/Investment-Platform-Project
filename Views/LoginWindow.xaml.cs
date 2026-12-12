using System.Windows;
using Investment_Platform_Project.ViewModel;
using Investment_Platform_Project.Model;

namespace Investment_Platform_Project.Views
{
    // חלון ההתחברות הראשי למערכת — מנתב למסוף מנהל או למסוף לקוח לפי סוג המשתמש
    public partial class LoginWindow : Window
    {
        private LoginViewModel viewModel = new LoginViewModel();

        public LoginWindow()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameBox.Text;
            string password = UserPasswordBox.Password;

            User loggedInUser = viewModel.AuthenticateUser(username, password);

            if (loggedInUser != null)
            {
                ErrorTextBlock.Text = "";
                if (loggedInUser is Manager)
                {
                    new ManagerWindow(loggedInUser).Show();
                }
                else
                {
                    new ClientWindow(loggedInUser).Show();
                }
                this.Close();
            }
            else
            {
                ErrorTextBlock.Text = "שם משתמש או סיסמה שגויים.";
            }
        }

        private void ShowRegisterWin(object sender, RoutedEventArgs e)
        {
            new RegisterWindow().Show();
            this.Close();
        }
    }
}